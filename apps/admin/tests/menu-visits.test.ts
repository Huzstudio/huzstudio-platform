import { test } from 'node:test';
import assert from 'node:assert/strict';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';
import { menuVisitSchema, menuVisitTotalSchema } from '../src/lib/contracts/menu-visits';
test('visit and total BFF routes allow only explicit reads', () => {
  for (const path of ['admin/v1/dine/visits', 'admin/v1/dine/visit-totals']) {
    assert.equal(allowedEndpoint('GET', path), true);
    for (const method of ['POST', 'PUT', 'DELETE'])
      assert.equal(allowedEndpoint(method, path), false);
  }
  assert.equal(allowedEndpoint('GET', 'internal/admin/v1/dine/visits'), false);
});
test('visit schemas cannot mistake an incomplete response for success', () => {
  assert.equal(menuVisitSchema.safeParse({ count: 42 }).success, false);
  assert.equal(menuVisitTotalSchema.safeParse({ count: 42 }).success, false);
});
