import { test } from 'node:test';
import assert from 'node:assert/strict';
import { sealData, unsealData } from 'iron-session';
import { resolveAccountConfiguration, validAccountSession } from '../src/lib/auth/policy.ts';
const password = 'Synthetic-account-cookie-password-for-tests-only';
const environment = { ACCOUNT_SESSION_PASSWORD: password };
test('deployment requires HTTPS, explicit issuer and independent app origins', () => {
  assert.equal(
    resolveAccountConfiguration(environment).callback,
    'http://127.0.0.1:3002/auth/callback',
  );
  assert.throws(() => resolveAccountConfiguration({ ...environment, NODE_ENV: 'production' }));
  assert.throws(() =>
    resolveAccountConfiguration({ ...environment, ACCOUNT_APP_ORIGIN: 'https://external.example' }),
  );
  assert.throws(() =>
    resolveAccountConfiguration({ ...environment, ACCOUNT_APP_ORIGIN: 'http://127.0.0.1:3000' }),
  );
  assert.throws(() =>
    resolveAccountConfiguration({ ...environment, ACCOUNT_SESSION_PASSWORD: '' }),
  );
  const config = resolveAccountConfiguration({
    ...environment,
    NODE_ENV: 'production',
    ACCOUNT_ISSUER: 'https://api.huzstudio.com/',
  });
  assert.equal(config.app, 'https://account.huzstudio.com');
  assert.equal(config.local, false);
});
test('session has a bounded lifetime and a purpose distinct from the login flow', () => {
  const session = {
    kind: 'account-session',
    version: 2,
    accessToken: 'synthetic',
    subject: 'user',
    expiresAt: Date.now() + 60000,
  };
  assert.equal(validAccountSession(session), true);
  for (const change of [
    { kind: 'account-flow' },
    { expiresAt: Date.now() - 1 },
    { expiresAt: Date.now() + 3600000 },
    { expiresAt: NaN },
    { accessToken: '' },
    { subject: '' },
  ]) {
    assert.equal(validAccountSession({ ...session, ...change }), false);
  }
});
test('encrypted cookies reject tampering and a different application key', async () => {
  const sealed = await sealData({ kind: 'account-session', subject: 'user' }, { password });
  assert.equal((await unsealData(sealed, { password })).subject, 'user');
  assert.deepEqual(await unsealData(sealed.slice(0, -12) + 'tampered', { password }), {});
  assert.deepEqual(
    await unsealData(sealed, { password: 'Different-synthetic-cookie-password-for-tests' }),
    {},
  );
});
