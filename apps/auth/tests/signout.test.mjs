import assert from 'node:assert/strict';
import { test } from 'node:test';
import { revokeBrowserSession } from '../src/lib/server/signout-policy.ts';

for (const status of [204, 401]) {
  test(`central sign-out uses the browser cookie, CSRF proof and tolerates ${status}`, async () => {
    const calls = [];
    await revokeBrowserSession(
      'https://identity.example',
      '__Host-Huzstudio.Public.Session=session; unrelated=secret',
      false,
      async (url, init) => {
        calls.push({ url, init });
        if (calls.length === 1)
          return new Response(JSON.stringify({ token: 'proof' }), {
            headers: {
              'Set-Cookie': '__Host-Huzstudio.Public.Csrf=fresh; Path=/; Secure; HttpOnly',
            },
          });
        return new Response(null, { status });
      },
    );
    assert.equal(calls.length, 2);
    assert.equal(calls[1].init.method, 'DELETE');
    assert.equal(calls[1].init.headers['X-CSRF-Token'], 'proof');
    assert.equal(
      calls[1].init.headers.Cookie,
      '__Host-Huzstudio.Public.Session=session; __Host-Huzstudio.Public.Csrf=fresh',
    );
    assert.equal(calls[1].init.redirect, 'manual');
  });
}
test('anonymous browser needs no product token or backend call', async () => {
  await revokeBrowserSession('https://identity.example', 'other=value', false, () => {
    throw new Error('Unexpected backend call');
  });
});
test('failed central revocation is never reported as successful sign-out', async () => {
  let calls = 0;
  await assert.rejects(
    revokeBrowserSession(
      'https://identity.example',
      '__Host-Huzstudio.Public.Session=session',
      false,
      async () => {
        calls++;
        return calls === 1
          ? Response.json({ token: 'proof' })
          : new Response(null, { status: 503 });
      },
    ),
    /not confirmed/,
  );
});
