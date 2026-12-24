import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  allowedEndpoint,
  filteredCookies,
  readBounded,
  validOrigin,
} from '../src/lib/server/proxy-policy';
test('BFF rejects arbitrary URLs, internal endpoints and unsupported methods', () => {
  for (const path of [
    'https://attacker.invalid',
    '../internal/admin/v1/users',
    'internal/admin/v1/users',
    'auth/v1/profile',
    'admin/v1/roles/../../',
    'admin/v1/overview?url=evil',
  ])
    assert.equal(allowedEndpoint('GET', path), false);
  assert.equal(allowedEndpoint('POST', 'admin/v1/overview'), false);
  assert.equal(allowedEndpoint('GET', 'admin/v1/users'), true);
  assert.equal(
    allowedEndpoint('PUT', 'admin/v1/roles/00000000-0000-0000-0000-000000000001/permissions'),
    true,
  );
});
test('Only realm-specific admin cookies leave the frontend', () => {
  const cookies =
    'Huzstudio.Public.LocalSession=public; Huzstudio.Admin.LocalSession=admin; tracking=secret; Huzstudio.Admin.LocalCsrf=csrf';
  assert.equal(
    filteredCookies(cookies, true),
    'Huzstudio.Admin.LocalSession=admin; Huzstudio.Admin.LocalCsrf=csrf',
  );
  assert.equal(filteredCookies(cookies, false), '');
  assert.equal(
    filteredCookies(
      '__Host-Huzstudio.Admin.Session=secure; Huzstudio.Admin.LocalSession=local',
      false,
    ),
    '__Host-Huzstudio.Admin.Session=secure',
  );
});
test('CSRF Origin requires an exact frontend origin', () => {
  for (const origin of [
    null,
    'null',
    'https://admin.huzstudio.com.evil.invalid',
    'https://huzstudio.com',
    'http://admin.huzstudio.com',
  ])
    assert.equal(validOrigin(origin, 'https://admin.huzstudio.com'), false);
  assert.equal(validOrigin('https://admin.huzstudio.com', 'https://admin.huzstudio.com'), true);
});
test('BFF bounds streamed bodies independently of Content-Length', async () => {
  const stream = new ReadableStream<Uint8Array>({
    start(controller) {
      controller.enqueue(new Uint8Array(8));
      controller.enqueue(new Uint8Array(8));
      controller.close();
    },
  });
  await assert.rejects(readBounded(stream, 10));
  assert.equal(
    (
      await readBounded(
        new ReadableStream({
          start(controller) {
            controller.enqueue(new Uint8Array(8));
            controller.close();
          },
        }),
        10,
      )
    ).length,
    8,
  );
});

test('User support permits only explicit security and media operations', () => {
  const path = 'admin/v1/users/00000000-0000-0000-0000-000000000001/';
  for (const area of ['security', 'media', 'photo'])
    assert.equal(allowedEndpoint('GET', path + area), true);
  assert.equal(allowedEndpoint('DELETE', path + 'photo'), true);
  for (const method of ['POST', 'PUT', 'DELETE'])
    assert.equal(allowedEndpoint(method, path + 'security'), false);
  assert.equal(allowedEndpoint('GET', path + 'photo/../secrets'), false);
});

test('Location catalog exposes only bounded read and status routes through BFF', () => {
  assert.equal(allowedEndpoint('GET', 'admin/v1/locations/entries'), true);
  assert.equal(allowedEndpoint('GET', 'admin/v1/locations/source'), true);
  assert.equal(allowedEndpoint('PUT', 'admin/v1/locations/entries/123/status'), true);
  for (const path of [
    'admin/v1/locations/import',
    'admin/v1/locations/entries/-1/status',
    'internal/admin/v1/locations/entries',
  ])
    assert.equal(allowedEndpoint('PUT', path), false);
  assert.equal(allowedEndpoint('DELETE', 'admin/v1/locations/entries/123'), false);
});

test('Mail routes expose only the fixed authorized management surface', () => {
  assert.equal(allowedEndpoint('GET', 'admin/v1/mail/messages'), true);
  assert.equal(allowedEndpoint('GET', 'admin/v1/mail/overview'), true);
  assert.equal(allowedEndpoint('POST', 'admin/v1/mail/messages'), true);
  assert.equal(
    allowedEndpoint('POST', 'admin/v1/mail/messages/11111111-1111-1111-1111-111111111111/retry'),
    true,
  );
  assert.equal(allowedEndpoint('DELETE', 'admin/v1/mail/messages'), false);
  assert.equal(allowedEndpoint('GET', 'internal/admin/v1/mail/messages'), false);
  assert.equal(allowedEndpoint('POST', 'admin/v1/mail/templates'), false);
});

test('Commercial catalog only exposes the explicit read and command flow', () => {
  for (const path of ['catalog/products', 'catalog/commands', 'discounts'])
    assert.equal(allowedEndpoint('GET', 'admin/v1/dine/billing/' + path), true);
  for (const path of [
    'catalog/preview',
    'catalog/commands',
    'catalog/commands/00000000-0000-0000-0000-000000000001/reconcile',
  ])
    assert.equal(allowedEndpoint('POST', 'admin/v1/dine/billing/' + path), true);
  for (const method of ['PATCH', 'DELETE', 'PUT'])
    assert.equal(allowedEndpoint(method, 'admin/v1/dine/billing/discounts'), false);
  assert.equal(allowedEndpoint('POST', 'admin/v1/dine/billing/discounts'), false);
  assert.equal(allowedEndpoint('POST', 'admin/v1/dine/billing/catalog/products'), false);
});
