import { test } from 'node:test';
import assert from 'node:assert/strict';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';
import { numericSample } from '../src/lib/contracts/operations';
import { readVersioned, write } from '../src/lib/api/client';
import { z } from 'zod';
const id = '00000000-0000-0000-0000-000000000001';
test('Management BFF exposes exact operations without opening public identity or arbitrary proxy', () => {
  for (const [method, path] of [
    ['GET', 'admin-auth/v1/mfa'],
    ['POST', 'admin-auth/v1/mfa/enable'],
    ['GET', `admin/v1/users/${id}`],
    ['PUT', `admin/v1/users/${id}/profile`],
    ['POST', `admin/v1/users/${id}/sessions/revoke`],
    ['PUT', `admin/v1/organizations/${id}/members/${id}`],
    ['DELETE', `admin/v1/organizations/${id}/products/test-product`],
    ['GET', 'admin/v1/products'],
    ['GET', 'admin/v1/operations/logs'],
    ...['metrics', 'health', 'endpoints', 'alerts', 'alert-history'].map((kind) => [
      'GET',
      'admin/v1/operations/' + kind,
    ]),
  ])
    assert.equal(allowedEndpoint(method, path), true, path);
  for (const [method, path] of [
    ['DELETE', `admin/v1/users/${id}`],
    ['DELETE', 'admin/v1/products/test-product'],
    ['POST', `admin-auth/v1/mfa/${id}/disable`],
    ['GET', 'auth/v1/mfa'],
    ['GET', 'admin/v1/operations/query'],
    ['GET', 'admin/v1/products/test/extra'],
    ['GET', 'admin/v1/products/..'],
    ['PUT', `admin/v1/organizations/${id}/products/Test`],
  ])
    assert.equal(allowedEndpoint(method, path), false, path);
});
test('Missing and non-finite telemetry never becomes healthy zero', () => {
  for (const value of ['', ' ', 'NaN', '+Inf', '-Inf', 'Infinity'])
    assert.equal(numericSample(value), null);
  assert.equal(numericSample('0'), 0);
  assert.equal(numericSample('0.012'), 0.012);
});
test('Versioned mutations forward the exact server ETag and reject missing versions', async () => {
  const original = globalThis.fetch;
  const seen: RequestInit[] = [];
  globalThis.fetch = async (_input, init) => {
    seen.push(init ?? {});
    return seen.length === 1
      ? new Response(JSON.stringify({ id: 'example' }), { headers: { etag: '"abcdef0123"' } })
      : seen.length === 2
        ? new Response(JSON.stringify({ token: 'test-csrf' }))
        : new Response(null, { status: 204 });
  };
  try {
    const resource = await readVersioned('admin/v1/products/example', z.object({ id: z.string() }));
    await write('admin/v1/products/example', 'PUT', { name: 'Example' }, resource.etag);
    assert.equal((seen[2].headers as Record<string, string>)['If-Match'], '"abcdef0123"');
    globalThis.fetch = async () => new Response('{}');
    await assert.rejects(() => readVersioned('example', z.object({})));
  } finally {
    globalThis.fetch = original;
  }
});
test('Operational reads serialize under the two-request host budget and recover after failure', async () => {
  const { readOperational } = await import('../src/lib/api/operational-read');
  const original = globalThis.fetch;
  let active = 0,
    maximum = 0,
    calls = 0;
  globalThis.fetch = async () => {
    active++;
    maximum = Math.max(maximum, active);
    const call = ++calls;
    await new Promise((resolve) => setTimeout(resolve, 5));
    active--;
    return call === 2
      ? new Response(null, { status: 503 })
      : new Response(JSON.stringify({ value: call }));
  };
  try {
    const schema = z.object({ value: z.number() });
    const results = await Promise.allSettled([
      readOperational('requests', schema),
      readOperational('duration', schema),
      readOperational('logs', schema),
    ]);
    assert.equal(maximum, 1);
    assert.equal(calls, 3);
    assert.deepEqual(
      results.map((result) => result.status),
      ['fulfilled', 'rejected', 'fulfilled'],
    );
  } finally {
    globalThis.fetch = original;
  }
});
