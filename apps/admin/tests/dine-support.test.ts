import { test } from 'node:test';
import assert from 'node:assert/strict';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';
import { dineSupportBodyLimit } from '../src/lib/server/dine-support-policy';
import { initialValues, objectSchema } from '../src/features/dine/support/support-contracts';
import { productFields, businessFields } from '../src/features/dine/support/support-definitions';
const base = 'admin/v1/dine/support/11111111-1111-4111-8111-111111111111';
test('support BFF exposes explicit organization resources and rejects proxy escapes', () => {
  for (const [method, path] of [
    ['GET', '/workspace'],
    ['PUT', '/workspace'],
    ['POST', '/menus'],
    ['GET', '/menus/11111111-1111-4111-8111-111111111111/editor'],
    ['POST', '/assets'],
    ['PUT', '/support-notes/11111111-1111-4111-8111-111111111111'],
  ])
    assert.equal(allowedEndpoint(method, base + path), true, path);
  for (const path of [
    '/arbitrary',
    '/billing/commands',
    '/organizations',
    '/../../users',
    '/workspace/extra',
  ])
    assert.equal(allowedEndpoint('POST', base + path), false, path);
  assert.equal(allowedEndpoint('PUT', base + '/assets'), false);
  assert.equal(dineSupportBodyLimit(base + '/assets'), 8 * 1024 * 1024);
  assert.equal(dineSupportBodyLimit(base + '/workspace'), 2 * 1024 * 1024);
});
test('support forms preserve business arrays and normalize nested wire fields without writing metadata', () => {
  const record = objectSchema.parse({
    businessInformation: {
      companyName: 'Cafe',
      socialLinks: [{ platform: 'Instagram', url: 'https://example.com' }],
    },
    businessRevision: 'stamp',
  });
  assert.equal(record.business_revision, 'stamp');
  const business = initialValues(
    businessFields,
    record.business_information as Record<string, unknown>,
  );
  assert.deepEqual(business.social_links, [{ platform: 'Instagram', url: 'https://example.com' }]);
  const product = initialValues(productFields, {
    name: 'Coffee',
    id: 'metadata',
    price_minor: 12500,
    is_visible: false,
    option_groups: [
      {
        id: 'metadata',
        name: 'Extras',
        kind: 'addon',
        max_selections: 1,
        options: [{ name: 'Milk', price_minor: 500, is_available: true, created_at: 'metadata' }],
      },
    ],
  });
  assert.equal(product.is_visible, false);
  assert.equal(product.price_minor, 12500);
  assert.equal(product.id, undefined);
  const groups = product.option_groups as Record<string, unknown>[];
  assert.equal(groups[0].id, undefined);
  assert.deepEqual(groups[0].options, [{ name: 'Milk', price_minor: 500, is_available: true }]);
});
