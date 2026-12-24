import assert from 'node:assert/strict';
import { test } from 'node:test';
import { listLocations } from '../src/lib/account/locations.ts';

const entry = (id, name, level = 0) => ({ id, name, level, countryCode: 'TR' });

test('countries load every page, remove duplicates and sort Turkish names alphabetically', async (t) => {
  const requests = [];
  t.mock.method(globalThis, 'fetch', async (url) => {
    requests.push(new URL(url, 'https://account.test'));
    return Response.json(
      requests.length === 1
        ? { items: [entry(1, 'Zambiya'), entry(2, 'Çin')], nextCursor: 'page-two' }
        : { items: [entry(3, 'Almanya'), entry(2, 'Çin')], nextCursor: null },
    );
  });
  const result = await listLocations(0);
  assert.deepEqual(
    result.map((item) => item.name),
    ['Almanya', 'Çin', 'Zambiya'],
  );
  assert.equal(requests[0].searchParams.get('kind'), 'country');
  assert.equal(requests[1].searchParams.get('after'), 'page-two');
});

test('administrative lists retain parent and country filters on every page and pass cancellation', async (t) => {
  const controller = new AbortController();
  const requests = [];
  t.mock.method(globalThis, 'fetch', async (url, options) => {
    const params = new URL(url, 'https://account.test').searchParams;
    requests.push(params);
    assert.equal(options.signal, controller.signal);
    assert.equal(params.get('parentId'), '34');
    assert.equal(params.get('country'), 'TR');
    assert.equal(params.get('kind'), 'administrative');
    return Response.json({
      items: [
        entry(requests.length, requests.length === 1 ? 'Üsküdar' : 'Adalar', 2),
        entry(99, 'Wrong level', 1),
      ],
      nextCursor: requests.length === 1 ? 'next' : null,
    });
  });
  assert.deepEqual(
    (await listLocations(2, 34, 'TR', controller.signal)).map((item) => item.name),
    ['Adalar', 'Üsküdar'],
  );
  assert.equal(requests.length, 2);
});

test('catalog errors and repeated pagination cursors fail instead of presenting an incomplete list', async (t) => {
  const mock = t.mock.method(globalThis, 'fetch', async () => new Response(null, { status: 503 }));
  await assert.rejects(listLocations(0), /yüklenemedi/);
  mock.mock.mockImplementation(async () => Response.json({ items: [], nextCursor: 'repeated' }));
  await assert.rejects(listLocations(0), /tamamlanamadı/);
});
