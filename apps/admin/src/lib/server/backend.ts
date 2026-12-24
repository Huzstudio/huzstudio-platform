import 'server-only';
import { filteredCookies } from './proxy-policy';
import { resolveBackendConfiguration } from './backend-configuration';
export function configuration() {
  return resolveBackendConfiguration(process.env);
}
export async function backendRequest(path: string, cookie: string, init: RequestInit = {}) {
  const config = configuration();
  const headers = new Headers(init.headers);
  headers.set('Accept', 'application/json');
  const selected = filteredCookies(cookie, config.local);
  if (selected) headers.set('Cookie', selected);
  return fetch(config.backend + '/' + path, {
    ...init,
    headers,
    cache: 'no-store',
    redirect: 'manual',
    signal: init.signal
      ? AbortSignal.any([
          init.signal,
          AbortSignal.timeout(path.startsWith('admin/v1/dine/support/') ? 10000 : 6000),
        ])
      : AbortSignal.timeout(path.startsWith('admin/v1/dine/support/') ? 10000 : 6000),
  });
}
