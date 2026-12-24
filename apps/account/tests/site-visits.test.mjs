import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { createHash, createHmac } from 'node:crypto';
import { test } from 'node:test';
import vm from 'node:vm';
import ts from 'typescript';
const require = createRequire(import.meta.url);
const source = ts.transpileModule(
  readFileSync(new URL('../src/lib/analytics/site-visits.ts', import.meta.url), 'utf8'),
  { compilerOptions: { module: ts.ModuleKind.CommonJS } },
).outputText;
function adapter() {
  const calls = [];
  const env = {
    SITE_VISITS_SIGNING_KEY: Buffer.alloc(32, 42).toString('base64'),
    SITE_VISITS_INGEST_URL: 'https://api.example.invalid/admin/v1/site-visits/ingest',
    SITE_VISITS_TRUST_PROXY: '1',
  };
  const context = {
    exports: {},
    require,
    process: { env },
    Buffer,
    URL,
    AbortSignal,
    fetch: async (url, init) => {
      calls.push({ url, ...init });
      return { ok: true };
    },
  };
  vm.runInNewContext(source, context);
  return { calls, env, record: context.exports.recordSiteVisit };
}
function request(values = {}, path = '/profile/customer-secret?token=secret') {
  return {
    method: 'GET',
    headers: new Headers({
      host: 'account.huzstudio.com',
      accept: 'text/html',
      'x-real-ip': '192.0.2.42',
      'cf-ipcountry': 'TR',
      'x-forwarded-for': '203.0.113.99',
      ...values,
    }),
    nextUrl: new URL('https://account.huzstudio.com' + path),
  };
}
test('server signs ingress IP and static route group without URL secrets, cookies or forwarded values', async () => {
  const { record, calls, env } = adapter();
  await record(request({ cookie: 'session=secret' }));
  assert.equal(calls.length, 1);
  const sent = calls[0],
    payload = JSON.parse(sent.body);
  assert.equal(payload.ipAddress, '192.0.2.42');
  assert.equal(payload.countryCode, 'TR');
  assert.equal(payload.site, 'account');
  assert.equal(payload.route, '/profile');
  assert.equal(sent.body.includes('secret'), false);
  assert.equal(sent.body.includes('203.0.113.99'), false);
  const expected = createHmac('sha256', Buffer.from(env.SITE_VISITS_SIGNING_KEY, 'base64'))
    .update(
      'huzstudio-site-visit.v1\n' +
        sent.headers['X-Visit-Time'] +
        '\n' +
        createHash('sha256').update(sent.body).digest('hex').toUpperCase(),
    )
    .digest('hex');
  assert.equal(sent.headers['X-Visit-Signature'], expected);
});
test('tracking excludes menus, APIs, prefetches, untrusted ingress, invalid IP and non-HTTPS targets', async () => {
  const { record, calls, env } = adapter();
  for (const headers of [
    { host: 'customer-dine.huzstudio.com' },
    { host: 'admin.huzstudio.com' },
    { 'next-router-prefetch': '1' },
    { purpose: 'prefetch' },
    { 'sec-purpose': 'prefetch;prerender' },
    { 'x-real-ip': '' },
    { 'x-real-ip': '192.0.2.1, 203.0.113.1' },
    { accept: 'application/json' },
  ])
    await record(request(headers));
  for (const path of [
    '/api/test',
    '/_next/static/a.js',
    '/sites/customer',
    '/auth/callback',
    '/favicon.ico',
  ])
    await record(request({}, path));
  await record({ ...request(), method: 'POST' });
  env.SITE_VISITS_TRUST_PROXY = '0';
  await record(request());
  env.SITE_VISITS_TRUST_PROXY = '1';
  env.SITE_VISITS_INGEST_URL = 'http://api.example.invalid/admin/v1/site-visits/ingest';
  await record(request());
  assert.equal(calls.length, 0);
});

test('country hint is normalized and unknown or malformed values remain unknown', async () => {
  const { record, calls } = adapter();
  for (const country of ['tr', 'XX', 'ZZ', 'T1', 'TR,US', '', 'Türkiye', 'ß'])
    await record(request({ 'cf-ipcountry': country }));
  assert.deepEqual(
    calls.map((call) => JSON.parse(call.body).countryCode),
    ['TR', null, null, null, null, null, null, null],
  );
});
