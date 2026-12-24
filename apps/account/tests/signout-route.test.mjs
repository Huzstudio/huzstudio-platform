import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { stripTypeScriptTypes } from 'node:module';
import vm from 'node:vm';
import { test } from 'node:test';
import { NextResponse } from 'next/server.js';

for (const state of ['expired', 'revoked', 'active', 'unavailable']) {
  test(`signout continuation safely handles an ${state} account session`, async () => {
    let destroyed = false;
    const source = stripTypeScriptTypes(
      readFileSync(new URL('../src/app/auth/signed-out/route.ts', import.meta.url), 'utf8'),
    )
      .replace(/^import .*$/gm, '')
      .replaceAll('export ', '');
    const context = vm.createContext({
      NextResponse,
      accountSession: async () => ({
        accessToken: 'synthetic',
        subject: 'user',
        destroy: () => {
          destroyed = true;
        },
      }),
      validAccountSession: () => state !== 'expired',
      verifyAccessToken: async () => {
        if (state === 'unavailable') throw new Error('Backend unavailable');
        return state === 'active';
      },
      configuration: () => ({ auth: 'https://auth.example' }),
    });
    const response = await vm.runInContext(source + '\nGET()', context);
    const invalid = ['expired', 'revoked'].includes(state);
    assert.equal(destroyed, invalid);
    assert.equal(response.status, invalid ? 307 : state === 'active' ? 409 : 503);
    if (invalid)
      assert.equal(response.headers.get('location'), 'https://auth.example/signout/finished');
  });
}
