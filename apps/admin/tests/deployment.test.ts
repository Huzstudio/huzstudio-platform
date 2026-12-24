import { strict as assert } from 'node:assert';
import { test } from 'node:test';
import { verifyDeployment } from '../scripts/verify-deployment.mjs';

const valid = {
  NODE_ENV: 'production',
  ADMIN_LOCAL_BACKEND: 'false',
  ADMIN_APP_ORIGIN: 'https://admin.example.com',
  ADMIN_BACKEND_ORIGIN: 'https://api.example.com',
};

test('deployment accepts independent HTTPS origins and rejects unsafe configuration', () => {
  assert.equal(verifyDeployment(valid), true);
  for (const [key, value] of Object.entries(valid)) {
    assert.throws(() => verifyDeployment({ ...valid, [key]: undefined }));
    if (key.endsWith('ORIGIN'))
      assert.throws(() => verifyDeployment({ ...valid, [key]: value.replace('https:', 'http:') }));
  }
  assert.throws(() => verifyDeployment({ ...valid, ADMIN_BACKEND_ORIGIN: valid.ADMIN_APP_ORIGIN }));
  assert.throws(() => verifyDeployment({ ...valid, ADMIN_LOCAL_BACKEND: 'true' }));
});
