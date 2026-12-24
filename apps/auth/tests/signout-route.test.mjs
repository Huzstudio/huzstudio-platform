import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { stripTypeScriptTypes } from 'node:module';
import vm from 'node:vm';
import { test } from 'node:test';
import { NextResponse } from 'next/server.js';

for (const origin of ['https://dine.example', 'https://attacker.example', null]) {
  test(`browser signout accepts only the registered product origin: ${origin}`, async () => {
    const expired = [];
    let revoked = false;
    const source = stripTypeScriptTypes(
      readFileSync(new URL('../src/app/signout/route.ts', import.meta.url), 'utf8'),
    )
      .replace(/^import .*$/gm, '')
      .replaceAll('export ', '');
    const context = vm.createContext({
      NextResponse,
      URL,
      process: { env: {} },
      ssoConfiguration: () => ({
        local: false,
        backend: 'https://identity.example',
        account: 'https://account.example',
        clients: [
          { scope: 'openid huzstudio.dine', callback: 'https://dine.example/auth/callback' },
        ],
      }),
      revokeBrowserSession: async () => {
        revoked = true;
      },
      cookieNames: () => ['__Host-Huzstudio.Public.Session', '__Host-Huzstudio.Public.Csrf'],
      cookies: async () => ({
        set: (name, value, options) => expired.push({ name, value, options }),
      }),
      request: {
        headers: new Headers(origin ? { Origin: origin } : {}),
        nextUrl: new URL('https://auth.example/signout'),
      },
    });
    const response = await vm.runInContext(source + '\nPOST(request)', context);
    assert.equal(response.status, origin === 'https://dine.example' ? 303 : 403);
    assert.equal(revoked, origin === 'https://dine.example');
    assert.equal(expired.length, revoked ? 3 : 0);
    for (const cookie of expired) {
      assert.equal(cookie.options.secure, true);
      assert.equal(cookie.options.path, '/');
      assert.equal(cookie.options.maxAge, 0);
    }
  });
}
