import { test } from 'node:test';
import assert from 'node:assert/strict';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';
import { money, minor } from '../src/features/billing/format';
test('Billing BFF permits only the bounded read and explicit command surfaces', () => {
  const base = 'admin/v1/dine/billing/businesses/00000000-0000-0000-0000-000000000001';
  for (const route of [
    'admin/v1/dine/billing/subscriptions',
    'admin/v1/dine/billing/orders',
    base,
    base + '/preview',
    base + '/provider',
    base + '/customer',
  ])
    assert.equal(allowedEndpoint('GET', route), true);
  assert.equal(allowedEndpoint('POST', base + '/commands'), true);
  assert.equal(
    allowedEndpoint('POST', base + '/commands/00000000-0000-0000-0000-000000000002/reconcile'),
    true,
  );
  assert.equal(
    allowedEndpoint('GET', base + '/orders/00000000-0000-0000-0000-000000000002/invoice'),
    true,
  );
  for (const method of ['PUT', 'DELETE'])
    assert.equal(allowedEndpoint(method, base + '/commands'), false);
  for (const route of [
    base + '/refunds',
    base + '/commands/arbitrary/reconcile',
    'internal/admin/v1/dine/billing/settings',
  ])
    assert.equal(allowedEndpoint('POST', route), false);
});
test('Billing money uses currency minor units and rejects rounding or negative refunds', () => {
  assert.equal(minor('12,34', 'TRY'), 1234);
  assert.equal(minor('12.345', 'TRY'), null);
  assert.equal(minor('-5', 'TRY'), null);
  assert.equal(minor('0', 'TRY'), null);
  assert.equal(minor('123', 'JPY'), 123);
  assert.equal(minor('123.4', 'JPY'), null);
  assert.equal(minor('999999999999999999', 'TRY'), null);
  assert.match(money(1234, 'TRY'), /12,34/);
  assert.match(money(123, 'JPY'), /123/);
});
