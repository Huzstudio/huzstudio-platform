import { test } from 'node:test';
import assert from 'node:assert/strict';
test('Concurrent widgets share one nonce-bearing script; failures allow a clean retry', async () => {
  const scripts = [];
  globalThis.window = { setTimeout };
  globalThis.document = {
    querySelector: () => ({ nonce: 'synthetic-nonce' }),
    createElement: () => ({
      remove() {
        this.removed = true;
      },
    }),
    head: {
      appendChild(script) {
        scripts.push(script);
      },
    },
  };
  const { loadTurnstile } = await import('../src/loader.js');
  const first = loadTurnstile();
  const second = loadTurnstile();
  assert.equal(first, second);
  assert.equal(scripts.length, 1);
  assert.equal(scripts[0].nonce, 'synthetic-nonce');
  const rejected = assert.rejects(first);
  scripts[0].onerror();
  await rejected;
  assert.equal(scripts[0].removed, true);
  const retry = loadTurnstile();
  assert.equal(scripts.length, 2);
  const api = { render() {}, remove() {} };
  window.turnstile = api;
  scripts[1].onload();
  assert.equal(await retry, api);
  assert.equal(await loadTurnstile(), api);
  delete globalThis.window;
  delete globalThis.document;
});
