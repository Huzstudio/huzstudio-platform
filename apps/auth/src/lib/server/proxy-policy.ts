const endpoints: Record<string, ReadonlySet<string>> = {
  GET: new Set(['csrf', 'challenge', 'profile']),
  POST: new Set([
    'registrations',
    'sessions',
    'email-confirmations',
    'email-confirmations/resend',
    'password-resets',
    'password-resets/complete',
    'email-changes/complete',
  ]),
  DELETE: new Set(['sessions/current']),
};

export function allowedEndpoint(method: string, path: string) {
  return endpoints[method]?.has(path) ?? false;
}

export function resolveConfiguration(environment: Record<string, string | undefined>) {
  const development = environment.NODE_ENV !== 'production';
  const app = new URL(environment.AUTH_APP_ORIGIN ?? (development ? 'http://127.0.0.1:3000' : ''));
  const backend = new URL(
    environment.AUTH_BACKEND_ORIGIN ?? (development ? 'http://127.0.0.1:5301' : ''),
  );
  const local =
    environment.AUTH_LOCAL_BACKEND === 'true' ||
    (development && environment.AUTH_LOCAL_BACKEND === undefined);
  const loopback = (url: URL) => ['127.0.0.1', 'localhost', '[::1]'].includes(url.hostname);
  for (const url of [app, backend]) {
    if (
      url.username ||
      url.password ||
      url.pathname !== '/' ||
      url.search ||
      url.hash ||
      (url.protocol !== 'https:' && !(local && loopback(url) && url.protocol === 'http:'))
    ) {
      throw new Error('Invalid auth origin configuration');
    }
  }
  if (local && !(loopback(app) && loopback(backend)))
    throw new Error('Local cookies require loopback origins');
  return { app: app.origin, backend: backend.origin, local };
}

export function cookieNames(local: boolean) {
  return local
    ? ['Huzstudio.Public.LocalSession', 'Huzstudio.Public.LocalCsrf']
    : ['__Host-Huzstudio.Public.Session', '__Host-Huzstudio.Public.Csrf'];
}

export function filteredCookies(header: string, local: boolean) {
  return header
    .split(';')
    .map((part) => part.trim())
    .filter((part) => cookieNames(local).includes(part.split('=', 1)[0]))
    .join('; ');
}

export function allowedCookie(cookie: string, local: boolean) {
  return (
    cookieNames(local).includes(cookie.slice(0, cookie.indexOf('='))) &&
    /;\s*httponly(?:;|$)/i.test(cookie) &&
    !/;\s*domain=/i.test(cookie) &&
    /;\s*path=\/(?:;|$)/i.test(cookie) &&
    (local || /;\s*secure(?:;|$)/i.test(cookie))
  );
}

export async function readBounded(stream: ReadableStream<Uint8Array> | null, maximum: number) {
  if (!stream) return new Uint8Array();
  const reader = stream.getReader();
  const chunks: Uint8Array[] = [];
  let size = 0;
  try {
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      size += value.byteLength;
      if (size > maximum) {
        await reader.cancel();
        throw new Error('Body limit exceeded');
      }
      chunks.push(value);
    }
  } finally {
    reader.releaseLock();
  }
  const result = new Uint8Array(size);
  let offset = 0;
  for (const chunk of chunks) {
    result.set(chunk, offset);
    offset += chunk.byteLength;
  }
  return result;
}
