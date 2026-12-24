import { resolveConfiguration } from './proxy-policy.ts';

type FirstPartyClient = {
  clientId: string;
  callback: string;
  scope: string;
};

function clientOrigin(value: string, local: boolean) {
  const origin = new URL(value);
  if (
    origin.username ||
    origin.password ||
    origin.pathname !== '/' ||
    origin.search ||
    origin.hash ||
    (local
      ? !['127.0.0.1', 'localhost', '[::1]'].includes(origin.hostname) ||
        !['http:', 'https:'].includes(origin.protocol)
      : origin.protocol !== 'https:')
  )
    throw new Error('Invalid first-party client origin');
  return origin.origin;
}

function clientIdentifier(value: string) {
  if (!/^[a-zA-Z0-9_-]{1,100}$/.test(value))
    throw new Error('Invalid first-party client identifier');
  return value;
}

export function ssoConfiguration(environment: Record<string, string | undefined>) {
  const base = resolveConfiguration(environment);
  const account = clientOrigin(
    environment.AUTH_ACCOUNT_ORIGIN ??
      (base.local ? 'http://127.0.0.1:3002' : 'https://account.huzstudio.com'),
    base.local,
  );
  const password = environment.AUTH_SSO_COOKIE_PASSWORD;
  const clientId = clientIdentifier(environment.AUTH_ACCOUNT_CLIENT_ID ?? 'huzstudio-account');
  if (!password || password.length < 32 || !password.trim() || account === base.app)
    throw new Error('Invalid SSO configuration');
  const callback = account + '/auth/callback';
  const clients: FirstPartyClient[] = [
    { clientId, callback, scope: 'openid huzstudio.profile huzstudio.account' },
  ];
  // A Dine deployment must be configured explicitly. Missing configuration keeps
  // the existing account-only allowlist, including in local development.
  if (environment.AUTH_DINE_ORIGIN !== undefined) {
    const dine = clientOrigin(environment.AUTH_DINE_ORIGIN, base.local);
    const dineClientId = clientIdentifier(environment.AUTH_DINE_CLIENT_ID ?? 'huzstudio-dine');
    if ([base.app, account, base.backend].includes(dine) || dineClientId === clientId)
      throw new Error('Dine requires an independent origin and client identifier');
    clients.push({
      clientId: dineClientId,
      callback: dine + '/auth/callback',
      scope: 'openid huzstudio.dine',
    });
  }
  return { ...base, account, callback, clientId, password, clients };
}

type SsoConfiguration = ReturnType<typeof ssoConfiguration>;
const keys = [
  'client_id',
  'redirect_uri',
  'response_type',
  'scope',
  'state',
  'nonce',
  'code_challenge',
  'code_challenge_method',
];
function selectedClient(params: URLSearchParams, config: SsoConfiguration) {
  return config.clients.find(
    (candidate) =>
      candidate.clientId === params.get('client_id') &&
      candidate.callback === params.get('redirect_uri') &&
      candidate.scope === params.get('scope'),
  );
}

export function validAuthorization(params: URLSearchParams, config: SsoConfiguration) {
  if (
    params.toString().length > 4096 ||
    [...params.keys()].some((key) => !keys.includes(key)) ||
    keys.some((key) => params.getAll(key).length !== 1)
  )
    return false;
  return (
    selectedClient(params, config) !== undefined &&
    params.get('response_type') === 'code' &&
    params.get('code_challenge_method') === 'S256' &&
    /^[a-zA-Z0-9_-]{43}$/.test(params.get('code_challenge') ?? '') &&
    ['state', 'nonce'].every((key) => /^[a-zA-Z0-9_-]{32,128}$/.test(params.get(key) ?? ''))
  );
}

export function validAuthorizationRedirect(
  location: URL,
  params: URLSearchParams,
  config: SsoConfiguration,
) {
  if (!validAuthorization(params, config)) return false;
  const client = selectedClient(params, config)!;
  const response = location.searchParams;
  const hasCode = response.has('code');
  const hasError = response.has('error');
  return (
    location.href.length <= 8192 &&
    location.origin + location.pathname === client.callback &&
    !location.username &&
    !location.password &&
    !location.hash &&
    response.getAll('state').length === 1 &&
    response.get('state') === params.get('state') &&
    hasCode !== hasError &&
    (hasCode ? Boolean(response.get('code')) : Boolean(response.get('error'))) &&
    (!hasCode || (!response.has('error_description') && !response.has('error_uri'))) &&
    (!response.has('iss') || response.get('iss') === config.backend + '/') &&
    [...response.keys()].every(
      (key) =>
        ['code', 'state', 'iss', 'error', 'error_description', 'error_uri'].includes(key) &&
        response.getAll(key).length === 1,
    )
  );
}

/** A fixed Dine registration intent is UI context, never an OAuth parameter or redirect URL. */
export function authorizationIntent(input: URLSearchParams, config: SsoConfiguration) {
  if (input.toString().length > 4096) return null;
  const screens = input.getAll('screen');
  if (screens.length > 1 || (screens.length === 1 && screens[0] !== 'register')) return null;
  const params = new URLSearchParams(input);
  params.delete('screen');
  if (!validAuthorization(params, config)) return null;
  if (screens.length && selectedClient(params, config)?.scope !== 'openid huzstudio.dine')
    return null;
  return { params, screen: screens.length ? ('register' as const) : ('signin' as const) };
}
