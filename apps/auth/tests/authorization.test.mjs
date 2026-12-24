import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  ssoConfiguration,
  authorizationIntent,
  validAuthorization,
  validAuthorizationRedirect,
} from '../src/lib/server/authorization-policy.ts';
const config = ssoConfiguration({
  AUTH_SSO_COOKIE_PASSWORD: 'Synthetic-authorization-cookie-password-for-tests-only',
});
function parameters() {
  return new URLSearchParams({
    client_id: config.clientId,
    redirect_uri: config.callback,
    response_type: 'code',
    scope: 'openid huzstudio.profile huzstudio.account',
    state: 's'.repeat(43),
    nonce: 'n'.repeat(43),
    code_challenge: 'c'.repeat(43),
    code_challenge_method: 'S256',
  });
}
test('authorization accepts only the registered first-party PKCE request', () => {
  assert.equal(validAuthorization(parameters(), config), true);
  for (const [key, value] of Object.entries({
    client_id: 'other',
    redirect_uri: 'https://untrusted.example',
    scope: 'openid offline_access',
    response_type: 'token',
    code_challenge_method: 'plain',
    state: '',
    nonce: '',
    extra: 'x',
  })) {
    const params = parameters();
    params.set(key, value);
    assert.equal(validAuthorization(params, config), false);
  }
  const duplicate = parameters();
  duplicate.append('redirect_uri', config.callback);
  assert.equal(validAuthorization(duplicate, config), false);
});
test('response cannot escape callback or change state', () => {
  const params = parameters();
  const valid = new URL(config.callback);
  valid.search = new URLSearchParams({ code: 'synthetic', state: params.get('state') }).toString();
  assert.equal(validAuthorizationRedirect(valid, params, config), true);
  for (const value of [
    'https://untrusted.example/?state=' + params.get('state'),
    config.callback + '?code=x&state=wrong',
    valid.href + '#token',
    valid.href + '&state=duplicate',
  ]) {
    assert.equal(validAuthorizationRedirect(new URL(value), params, config), false);
  }
});

test('Dine has a separate explicit client, callback and product scope', () => {
  const environment = {
    AUTH_SSO_COOKIE_PASSWORD: 'Synthetic-authorization-cookie-password-for-tests-only',
    AUTH_DINE_ORIGIN: 'http://127.0.0.1:3003',
  };
  const enabled = ssoConfiguration(environment);
  const dine = parameters();
  dine.set('client_id', 'huzstudio-dine');
  dine.set('redirect_uri', environment.AUTH_DINE_ORIGIN + '/auth/callback');
  dine.set('scope', 'openid huzstudio.dine');
  assert.equal(validAuthorization(dine, config), false);
  assert.equal(validAuthorization(dine, enabled), true);
  assert.equal(validAuthorization(parameters(), enabled), true);
  for (const [key, value] of [
    ['redirect_uri', enabled.callback],
    ['scope', 'openid huzstudio.profile huzstudio.account'],
    ['scope', 'openid huzstudio.dine huzstudio.account'],
    ['scope', 'openid huzstudio.dine offline_access'],
    ['redirect_uri', environment.AUTH_DINE_ORIGIN + '/auth/callback?next=untrusted'],
    ['redirect_uri', environment.AUTH_DINE_ORIGIN + '/auth/callback/'],
    ['redirect_uri', 'https://untrusted.example/auth/callback'],
  ]) {
    const changed = new URLSearchParams(dine);
    changed.set(key, value);
    assert.equal(validAuthorization(changed, enabled), false, key + ': ' + value);
  }
  const response = new URL(dine.get('redirect_uri'));
  response.search = new URLSearchParams({ code: 'synthetic', state: dine.get('state') });
  assert.equal(validAuthorizationRedirect(response, dine, enabled), true);
  const swapped = new URL(enabled.callback + response.search);
  assert.equal(validAuthorizationRedirect(swapped, dine, enabled), false);
  assert.equal(validAuthorizationRedirect(response, parameters(), enabled), false);
});

test('Dine configuration rejects mixed origins, malformed URLs and duplicate client IDs', () => {
  const environment = {
    AUTH_SSO_COOKIE_PASSWORD: 'Synthetic-authorization-cookie-password-for-tests-only',
  };
  for (const origin of [
    '',
    'http://127.0.0.1:3000',
    'http://127.0.0.1:3002',
    'http://127.0.0.1:5301',
    'http://127.0.0.1:3003/path',
    'http://127.0.0.1:3003?query=x',
    'http://127.0.0.1:3003#fragment',
    'http://user:secret@127.0.0.1:3003',
    'http://untrusted.example',
    'https://dine.huzstudio.com',
  ]) {
    assert.throws(() => ssoConfiguration({ ...environment, AUTH_DINE_ORIGIN: origin }));
  }
  for (const id of ['huzstudio-account', '', 'with space', '../dine']) {
    assert.throws(() =>
      ssoConfiguration({
        ...environment,
        AUTH_DINE_ORIGIN: 'http://127.0.0.1:3003',
        AUTH_DINE_CLIENT_ID: id,
      }),
    );
  }
  const production = ssoConfiguration({
    ...environment,
    NODE_ENV: 'production',
    AUTH_APP_ORIGIN: 'https://auth.huzstudio.com',
    AUTH_BACKEND_ORIGIN: 'https://api.huzstudio.com',
    AUTH_DINE_ORIGIN: 'https://dine.huzstudio.com',
  });
  assert.equal(production.clients[1].callback, 'https://dine.huzstudio.com/auth/callback');
});

test('authorization responses reject ambiguous results and untrusted issuers', () => {
  const params = parameters();
  const base = config.callback + '?code=synthetic&state=' + params.get('state');
  for (const address of [
    base + '&code=second',
    base + '&error=login_required',
    base + '&iss=https%3A%2F%2Funtrusted.example%2F',
    base + '&iss=' + encodeURIComponent(config.backend + '/') + '&iss=duplicate',
    base + '&error_description=unexpected',
    config.callback + '?state=' + params.get('state'),
    config.callback + '?code=&state=' + params.get('state'),
    config.callback + '?error=&state=' + params.get('state'),
  ]) {
    assert.equal(validAuthorizationRedirect(new URL(address), params, config), false);
  }
  const error = new URL(config.callback);
  error.search = new URLSearchParams({ error: 'login_required', state: params.get('state') });
  assert.equal(validAuthorizationRedirect(error, params, config), true);
  const issuer = new URL(base + '&iss=' + encodeURIComponent(config.backend + '/'));
  assert.equal(validAuthorizationRedirect(issuer, params, config), true);
});

test('Dine registration intent is fixed and stripped before the protocol bridge', () => {
  const configured = ssoConfiguration({
    AUTH_SSO_COOKIE_PASSWORD: 'Synthetic-authorization-cookie-password-for-tests-only',
    AUTH_DINE_ORIGIN: 'http://127.0.0.1:3003',
  });
  const dine = parameters();
  dine.set('client_id', 'huzstudio-dine');
  dine.set('redirect_uri', 'http://127.0.0.1:3003/auth/callback');
  dine.set('scope', 'openid huzstudio.dine');
  dine.set('screen', 'register');
  assert.equal(validAuthorization(dine, configured), false);
  const intent = authorizationIntent(dine, configured);
  assert.equal(intent.screen, 'register');
  assert.equal(intent.params.has('screen'), false);
  assert.equal(validAuthorization(intent.params, configured), true);
  assert.equal(dine.get('screen'), 'register');
  const regular = authorizationIntent(intent.params, configured);
  assert.equal(regular.screen, 'signin');
  const account = parameters();
  account.set('screen', 'register');
  assert.equal(authorizationIntent(account, configured), null);
  for (const screen of ['https://untrusted.example', '/register', 'signin', '']) {
    const invalid = new URLSearchParams(dine);
    invalid.set('screen', screen);
    assert.equal(authorizationIntent(invalid, configured), null);
  }
  dine.append('screen', 'register');
  assert.equal(authorizationIntent(dine, configured), null);
});
