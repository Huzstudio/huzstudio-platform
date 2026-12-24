import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import vm from 'node:vm';
import ts from 'typescript';

test('session checks coalesce browser events and back off after service failures', async () => {
  let now = 0;
  let calls = 0;
  let status = 200;
  let interval;
  let cleanup;
  const events = new Map();
  const redirects = [];
  const source = readFileSync(
    new URL('../src/components/account/session-monitor.tsx', import.meta.url),
    'utf8',
  ).replace("import { useEffect } from 'react';", 'const useEffect = globalThis.effect;');
  const compiled = ts.transpileModule(source, {
    compilerOptions: { module: ts.ModuleKind.CommonJS },
  }).outputText;
  const context = {
    exports: {},
    effect: (callback) => {
      cleanup = callback();
    },
    Date: { now: () => now },
    document: {
      visibilityState: 'visible',
      addEventListener: (name, callback) => events.set(name, callback),
      removeEventListener: (name) => events.delete(name),
    },
    window: {
      location: { pathname: '/signed-in', replace: (url) => redirects.push(url) },
      setInterval: (callback) => {
        interval = callback;
        return 1;
      },
      clearInterval: () => {},
      addEventListener: (name, callback) => events.set(name, callback),
      removeEventListener: (name) => events.delete(name),
    },
    fetch: async () => {
      calls++;
      return { status };
    },
  };
  vm.runInNewContext(compiled, context);
  context.exports.AccountSessionMonitor({ signInUrl: '/signin' });
  const flush = () => new Promise((resolve) => setImmediate(resolve));
  await flush();
  await events.get('focus')();
  await events.get('pageshow')();
  assert.equal(calls, 1);
  now = 15000;
  status = 429;
  await interval();
  await flush();
  assert.equal(calls, 2);
  now = 30000;
  await interval();
  await flush();
  assert.equal(calls, 2);
  now = 75000;
  status = 401;
  await interval();
  await flush();
  assert.equal(calls, 3);
  assert.deepEqual(redirects, ['/signin']);
  now = 100000;
  await interval();
  await flush();
  assert.equal(calls, 3);
  cleanup();
  assert.equal(events.size, 0);
});
