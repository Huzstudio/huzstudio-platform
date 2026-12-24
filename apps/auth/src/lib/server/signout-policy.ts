import { allowedCookie, cookieNames, filteredCookies, readBounded } from './proxy-policy.ts';

/** Revoke the browser's current central session, even if the product token has expired. */
export async function revokeBrowserSession(
  backend: string,
  cookie: string,
  local: boolean,
  send: typeof fetch = fetch,
) {
  const selected = filteredCookies(cookie, local);
  if (!selected.split(';').some((part) => part.trim().startsWith(cookieNames(local)[0] + '=')))
    return;
  const options = {
    cache: 'no-store',
    redirect: 'manual',
    signal: AbortSignal.timeout(8000),
  } as const;
  const csrf = await send(backend + '/auth/v1/csrf', {
    ...options,
    headers: { Cookie: selected, Accept: 'application/json' },
  });
  if (!csrf.ok) throw new Error('Central sign-out unavailable');
  const proof = JSON.parse(new TextDecoder().decode(await readBounded(csrf.body, 16384)));
  if (typeof proof.token !== 'string' || !proof.token || proof.token.length > 8192)
    throw new Error('Invalid sign-out proof');
  const jar = new Map(
    selected.split(';').map((part) => {
      const index = part.indexOf('=');
      return [part.slice(0, index).trim(), part.slice(index + 1)];
    }),
  );
  for (const value of csrf.headers.getSetCookie()) {
    if (!allowedCookie(value, local)) continue;
    const pair = value.split(';')[0];
    const index = pair.indexOf('=');
    jar.set(pair.slice(0, index), pair.slice(index + 1));
  }
  const response = await send(backend + '/auth/v1/sessions/current', {
    ...options,
    method: 'DELETE',
    headers: {
      Cookie: [...jar].map(([name, value]) => name + '=' + value).join('; '),
      'X-CSRF-Token': proof.token,
      Accept: 'application/json',
    },
  });
  await response.body?.cancel();
  if (![204, 401].includes(response.status)) throw new Error('Central sign-out not confirmed');
}
