import { test } from 'node:test';
import assert from 'node:assert/strict';
import { allowedOperation, boundedBody } from '../src/lib/account/proxy-policy.ts';
test('account proxy exposes only owned account operations', () => {
  assert.equal(allowedOperation('PUT', 'profile'), true);
  assert.equal(allowedOperation('POST', 'password-changes'), true);
  assert.equal(allowedOperation('DELETE', 'sessions/12345678-abcd-1234-abcd-123456789abc'), true);
  assert.equal(allowedOperation('GET', 'mail/preferences'), true);
  assert.equal(allowedOperation('PUT', 'mail/preferences'), true);
  assert.equal(allowedOperation('DELETE', 'mail/preferences'), false);
  assert.equal(allowedOperation('POST', 'mail/unsubscribe'), false);
  for (const path of [
    '../admin',
    'sessions/invalid',
    'registrations',
    'mfa/unknown',
    'https://untrusted.example',
    'sessions/other',
    'profile/photo/extra',
  ]) {
    assert.equal(allowedOperation('POST', path), false);
    assert.equal(allowedOperation('DELETE', path), false);
  }
});
test('request limits also apply to bodies without Content-Length', async () => {
  assert.equal(
    await boundedBody(new Request('http://test.invalid', { method: 'POST', body: 'small' }), 8),
    'small',
  );
  await assert.rejects(
    () =>
      boundedBody(new Request('http://test.invalid', { method: 'POST', body: 'large-body' }), 4),
    /body_limit/,
  );
});

test('language preference is narrowly exposed for read/write and no other preference paths', () => {
  assert.equal(allowedOperation('GET', 'preferences/language'), true);
  assert.equal(allowedOperation('PUT', 'preferences/language'), true);
  for (const method of ['POST', 'DELETE', 'PATCH'])
    assert.equal(allowedOperation(method, 'preferences/language'), false);
  assert.equal(allowedOperation('PUT', 'preferences/language/other'), false);
});
