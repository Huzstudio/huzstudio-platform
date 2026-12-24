export function resolveAccountConfiguration(environment: Record<string, string | undefined>) {
  const development = environment.NODE_ENV !== 'production';
  const local =
    environment.ACCOUNT_LOCAL_DEVELOPMENT === 'true' ||
    (development && environment.ACCOUNT_LOCAL_DEVELOPMENT === undefined);
  const app = new URL(
    environment.ACCOUNT_APP_ORIGIN ??
      (local ? 'http://127.0.0.1:3002' : 'https://account.huzstudio.com'),
  );
  const auth = new URL(
    environment.ACCOUNT_AUTH_ORIGIN ??
      (local ? 'http://127.0.0.1:3000' : 'https://auth.huzstudio.com'),
  );
  const issuer = new URL(environment.ACCOUNT_ISSUER ?? (local ? 'http://127.0.0.1:5301/' : ''));
  for (const url of [app, auth, issuer]) {
    if (
      url.username ||
      url.password ||
      url.pathname !== '/' ||
      url.search ||
      url.hash ||
      (local
        ? !['127.0.0.1', 'localhost', '[::1]'].includes(url.hostname) ||
          !['http:', 'https:'].includes(url.protocol)
        : url.protocol !== 'https:')
    )
      throw new Error('Invalid account origin configuration');
  }
  const password = environment.ACCOUNT_SESSION_PASSWORD;
  const clientId = environment.ACCOUNT_CLIENT_ID ?? 'huzstudio-account';
  if (
    !password ||
    password.length < 32 ||
    !password.trim() ||
    !/^[a-zA-Z0-9_-]{1,100}$/.test(clientId) ||
    app.origin === auth.origin
  )
    throw new Error('Invalid account session configuration');
  return {
    app: app.origin,
    auth: auth.origin,
    issuer: issuer.href,
    callback: app.origin + '/auth/callback',
    clientId,
    local,
    password,
  };
}

export function validAccountSession(value: {
  kind?: unknown;
  version?: unknown;
  accessToken?: unknown;
  subject?: unknown;
  expiresAt?: unknown;
}): value is {
  kind: 'account-session';
  version: 2;
  accessToken: string;
  subject: string;
  expiresAt: number;
} {
  return (
    value.kind === 'account-session' &&
    value.version === 2 &&
    typeof value.accessToken === 'string' &&
    value.accessToken.length > 0 &&
    value.accessToken.length < 8192 &&
    typeof value.subject === 'string' &&
    value.subject.length > 0 &&
    typeof value.expiresAt === 'number' &&
    Number.isFinite(value.expiresAt) &&
    value.expiresAt > Date.now() &&
    value.expiresAt <= Date.now() + 300000
  );
}
