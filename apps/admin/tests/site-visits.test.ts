import assert from 'node:assert/strict';
import { test } from 'node:test';
import { allowedEndpoint } from '../src/lib/server/proxy-policy';
import { siteVisitSchema } from '../src/lib/contracts/site-visits';
test('site visit BFF exposes read only and rejects ingestion or internal paths', () => {
  assert.equal(allowedEndpoint('GET', 'admin/v1/site-visits'), true);
  for (const method of ['POST', 'PUT', 'DELETE'])
    assert.equal(allowedEndpoint(method, 'admin/v1/site-visits'), false);
  for (const method of ['GET', 'POST'])
    assert.equal(allowedEndpoint(method, 'admin/v1/site-visits/ingest'), false);
  assert.equal(allowedEndpoint('GET', 'internal/site-visits'), false);
  assert.equal(
    siteVisitSchema.safeParse({
      id: '79255610-37a8-43dc-9e9e-a6025d7fd167',
      site: 'customer',
      ipAddress: '192.0.2.1',
      route: '/',
      browser: 'unknown',
      device: 'unknown',
      createdAt: new Date().toISOString(),
    }).success,
    false,
  );
});

import { visitCountry } from '../src/lib/format/visit-country';
test('country names are Turkish with an explicit unknown fallback', () => {
  assert.equal(visitCountry('TR'), 'Türkiye (TR)');
  assert.equal(visitCountry('US'), 'Amerika Birleşik Devletleri (US)');
  for (const code of [null, 'XX', 'ZZ', 'TR,US', ''])
    assert.equal(visitCountry(code), 'Bilinmiyor');
});
