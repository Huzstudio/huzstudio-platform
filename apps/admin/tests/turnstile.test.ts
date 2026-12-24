import { test } from 'node:test';
import assert from 'node:assert/strict';
import { write } from '../src/lib/api/client';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';

test('Shared mutation transport carries proof in a header without changing form contracts', async () => {
  const original = globalThis.fetch;
  let calls = 0;
  globalThis.fetch = async (_input, init) => {
    calls++;
    if (calls === 1) return Response.json({ token: 'synthetic-csrf' });
    assert.equal(new Headers(init?.headers).get('X-Turnstile-Token'), 'synthetic-proof');
    assert.deepEqual(JSON.parse(String(init?.body)), { email: 'synthetic@example.invalid' });
    return new Response(null, { status: 204 });
  };
  try {
    await write(
      'admin-auth/v1/password-resets',
      'POST',
      { email: 'synthetic@example.invalid' },
      undefined,
      'synthetic-proof',
    );
    assert.equal(calls, 2);
  } finally {
    globalThis.fetch = original;
  }
});
test('Only public admin challenge configuration crosses the BFF boundary', () => {
  assert.equal(allowedEndpoint('GET', 'admin-auth/v1/challenge'), true);
  assert.equal(allowedEndpoint('POST', 'admin-auth/v1/challenge'), false);
  assert.equal(allowedEndpoint('GET', 'auth/v1/challenge'), false);
});
