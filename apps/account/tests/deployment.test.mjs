import assert from 'node:assert/strict';
import { test } from 'node:test';
import { verifyDeployment } from '../scripts/verify-deployment.mjs';
const valid = {
  NODE_ENV: 'production',
  ACCOUNT_LOCAL_DEVELOPMENT: 'false',
  ACCOUNT_APP_ORIGIN: 'https://account.example.com',
  ACCOUNT_AUTH_ORIGIN: 'https://auth.example.com',
  ACCOUNT_ISSUER: 'https://api.example.com/',
  ACCOUNT_LOCATION_ORIGIN: 'https://api.example.com',
  ACCOUNT_SESSION_PASSWORD: 'test-only-independent-cookie-secret-0000',
};
test('deployment accepts explicit HTTPS configuration and rejects unsafe overrides', () => {
  assert.equal(verifyDeployment(valid), true);
  for (const [key, value] of Object.entries(valid)) {
    assert.throws(() => verifyDeployment({ ...valid, [key]: undefined }));
    if (key.endsWith('ORIGIN') || key.endsWith('ISSUER'))
      assert.throws(() => verifyDeployment({ ...valid, [key]: value.replace('https:', 'http:') }));
  }
});
