import { test } from 'node:test';
import assert from 'node:assert/strict';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';
import { dineBusinessSchema } from '../src/lib/contracts/dine';
test('Dine BFF exposes only the three read routes', () => {
  for (const path of [
    'admin/v1/dine/businesses',
    'admin/v1/dine/issues',
    'admin/v1/dine/businesses/00000000-0000-0000-0000-000000000001',
  ]) {
    assert.equal(allowedEndpoint('GET', path), true);
    for (const method of ['POST', 'PUT', 'DELETE'])
      assert.equal(allowedEndpoint(method, path), false);
  }
  for (const path of [
    'internal/admin/v1/dine/businesses',
    'admin/v1/dine/businesses/../issues',
    'admin/v1/dine/businesses/no-id',
    'admin/v1/dine/settings',
  ])
    assert.equal(allowedEndpoint('GET', path), false);
});
test('Dine contracts reject fabricated incomplete success responses', () => {
  assert.equal(dineBusinessSchema.safeParse({ id: 'bad', name: 'Example' }).success, false);
});
