import { test } from 'node:test';
import assert from 'node:assert/strict';
import { z } from 'zod';
import { readVersioned } from '../src/lib/api/client';

test('Versioned reads forward cancellation rather than leaving stale work running', async () => {
  const original = globalThis.fetch;
  const controller = new AbortController();
  let received: AbortSignal | null | undefined;
  globalThis.fetch = async (_input, init) => {
    received = init?.signal;
    return new Response(JSON.stringify({ value: 1 }), { headers: { etag: '"abc123"' } });
  };
  try {
    const result = await readVersioned(
      'admin/v1/users/synthetic',
      z.object({ value: z.number() }),
      controller.signal,
    );
    assert.equal(received, controller.signal);
    assert.equal(result.etag, '"abc123"');
  } finally {
    globalThis.fetch = original;
  }
});
