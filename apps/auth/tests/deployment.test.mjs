import assert from 'node:assert/strict';
import { test } from 'node:test';
import { verifyDeployment } from '../scripts/verify-deployment.mjs';
const valid = {
  NODE_ENV: 'production',
  AUTH_LOCAL_BACKEND: 'false',
  AUTH_APP_ORIGIN: 'https://auth.example.com',
  AUTH_BACKEND_ORIGIN: 'https://api.example.com',
  AUTH_ACCOUNT_ORIGIN: 'https://account.example.com',
  AUTH_SSO_COOKIE_PASSWORD: 'test-only-independent-cookie-secret-0000',
};
test('deployment accepts explicit HTTPS configuration and rejects unsafe overrides', () => {
  assert.equal(verifyDeployment(valid), true);
  assert.equal(verifyDeployment({ ...valid, AUTH_DINE_ORIGIN: undefined }), true);
  for (const [key, value] of Object.entries(valid)) {
    assert.throws(() => verifyDeployment({ ...valid, [key]: undefined }));
    if (key.endsWith('ORIGIN') || key.endsWith('ISSUER'))
      assert.throws(() => verifyDeployment({ ...valid, [key]: value.replace('https:', 'http:') }));
  }
});
