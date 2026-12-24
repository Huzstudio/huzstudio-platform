import 'server-only';
import { filteredCookies, resolveConfiguration } from './proxy-policy';

export function configuration() {
  return resolveConfiguration(process.env);
}

export async function backendRequest(path: string, cookie: string, init: RequestInit = {}) {
  const config = configuration();
  const headers = new Headers(init.headers);
  headers.set('Accept', 'application/json');
  const selected = filteredCookies(cookie, config.local);
  if (selected) headers.set('Cookie', selected);
  return fetch(`${config.backend}/auth/v1/${path}`, {
    ...init,
    headers,
    cache: 'no-store',
    redirect: 'manual',
    signal: init.signal
      ? AbortSignal.any([init.signal, AbortSignal.timeout(8000)])
      : AbortSignal.timeout(8000),
  });
}
