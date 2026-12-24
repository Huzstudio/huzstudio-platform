import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  allowedEndpoint,
  resolveConfiguration,
  filteredCookies,
  allowedCookie,
  readBounded,
} from '../src/lib/server/proxy-policy.ts';

test('proxy exposes only public authentication operations', () => {
  assert.equal(allowedEndpoint('POST', 'sessions'), true);
  assert.equal(allowedEndpoint('DELETE', 'sessions/current'), true);
  for (const path of [
    '../admin-auth/v1/sessions',
    'admin-auth/v1/sessions',
    'mfa/setup',
    'profile/photo',
    'sessions/anything',
  ]) {
    assert.equal(allowedEndpoint('POST', path), false);
  }
  assert.equal(allowedEndpoint('GET', 'registrations'), false);
});
test('deployment configuration fails closed and local cookies stay on loopback', () => {
  assert.throws(() => resolveConfiguration({ NODE_ENV: 'production' }));
  const secure = {
    NODE_ENV: 'production',
    AUTH_APP_ORIGIN: 'https://auth.huzstudio.com',
    AUTH_BACKEND_ORIGIN: 'https://api.huzstudio.com',
  };
  assert.equal(resolveConfiguration(secure).local, false);
  for (const origin of [
    'http://evil.example',
    'https://auth.huzstudio.com/path',
    'https://user:pass@auth.huzstudio.com',
    'https://auth.huzstudio.com/?q=1',
  ]) {
    assert.throws(() => resolveConfiguration({ ...secure, AUTH_APP_ORIGIN: origin }));
  }
  assert.throws(() => resolveConfiguration({ ...secure, AUTH_LOCAL_BACKEND: 'true' }));
  assert.equal(resolveConfiguration({ NODE_ENV: 'development' }).backend, 'http://127.0.0.1:5301');
});
test('admin cookies and application cookies never reach the public backend', () => {
  const header =
    'Huzstudio.Admin.LocalSession=admin; Huzstudio.Public.LocalSession=public; other=value';
  assert.equal(filteredCookies(header, true), 'Huzstudio.Public.LocalSession=public');
  assert.equal(filteredCookies(header, false), '');
  assert.equal(
    allowedCookie('Huzstudio.Public.LocalSession=value; Path=/; HttpOnly; SameSite=Lax', true),
    true,
  );
  assert.equal(
    allowedCookie(
      'Huzstudio.Public.LocalSession=value; Path=/; HttpOnly; Domain=.huzstudio.com',
      true,
    ),
    false,
  );
  assert.equal(
    allowedCookie('__Host-Huzstudio.Public.Session=value; Path=/; HttpOnly', false),
    false,
  );
  assert.equal(
    allowedCookie('__Host-Huzstudio.Public.Session=value; Path=/; HttpOnly; Secure', false),
    true,
  );
});
test('request and response streams are bounded', async () => {
  const stream = () =>
    new ReadableStream({
      start(controller) {
        controller.enqueue(new Uint8Array(12));
        controller.close();
      },
    });
  assert.equal((await readBounded(stream(), 12)).length, 12);
  await assert.rejects(() => readBounded(stream(), 11));
});
