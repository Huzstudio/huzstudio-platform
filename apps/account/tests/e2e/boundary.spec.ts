import { test, expect } from '@playwright/test';
test('anonymous and forged sessions cannot open account content', async ({ request }) => {
  for (const cookie of [
    '',
    'Huzstudio.Account.Session=forged',
    'Huzstudio.Public.LocalSession=forged',
  ]) {
    const response = await request.get('/', { maxRedirects: 0, headers: { Cookie: cookie } });
    expect(response.status()).toBe(307);
    expect(response.headers().location).toBe('/auth/login');
  }
});
test('missing or forged callback flows fail closed', async ({ request }) => {
  for (const query of ['', '?code=forged&state=forged', '?error=access_denied&state=forged']) {
    const response = await request.get('/auth/callback' + query, { maxRedirects: 0 });
    expect(response.status()).toBe(400);
    expect(response.headers()['cache-control']).toContain('no-store');
    expect(response.headers()['referrer-policy']).toBe('no-referrer');
  }
});
test('login only redirects to configured first-party auth with PKCE', async ({ request }) => {
  const response = await request.get('/auth/login?returnTo=https://untrusted.example', {
    maxRedirects: 0,
  });
  expect(response.status()).toBe(307);
  const target = new URL(response.headers().location);
  expect(target.origin + target.pathname).toBe('http://127.0.0.1:3101/authorize');
  expect(target.searchParams.get('redirect_uri')).toBe('http://127.0.0.1:3202/auth/callback');
  expect(target.searchParams.get('code_challenge_method')).toBe('S256');
  expect(target.searchParams.get('scope')).toBe('openid huzstudio.profile huzstudio.account');
  expect(target.searchParams.has('returnTo')).toBe(false);
  const cookies = await request.storageState();
  const flow = cookies.cookies.find((cookie) => cookie.name === 'Huzstudio.Account.Flow');
  expect(flow?.httpOnly).toBe(true);
  expect(flow?.sameSite).toBe('Lax');
  expect(flow?.domain).toBe('127.0.0.1');
});

test('account BFF rejects anonymous requests and cross-origin mutations', async ({ request }) => {
  expect((await request.get('/api/account/profile')).status()).toBe(401);
  expect((await request.get('/api/locations?kind=country')).status()).toBe(401);
  expect((await request.get('/api/account/admin')).status()).toBe(404);
  expect(
    (
      await request.put('/api/account/profile', {
        data: {},
        headers: { Origin: 'https://untrusted.example', 'X-Account-Request': '1' },
      })
    ).status(),
  ).toBe(403);
  expect(
    (
      await request.put('/api/account/profile', {
        data: {},
        headers: { Origin: 'http://127.0.0.1:3202' },
      })
    ).status(),
  ).toBe(403);
});
