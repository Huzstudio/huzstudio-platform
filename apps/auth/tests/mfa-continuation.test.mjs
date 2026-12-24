import assert from 'node:assert/strict';
import { test } from 'node:test';
import { authWrite, AuthError } from '../src/lib/auth/client.ts';

test('only an explicit session MFA response triggers continuation; invalid credentials remain errors', async (t) => {
  let status = 409;
  let code = 'two_factor_required';
  t.mock.method(globalThis, 'fetch', async (url) =>
    url.endsWith('/csrf')
      ? Response.json({ token: 'synthetic-csrf' })
      : Response.json({ code }, { status }),
  );
  await assert.rejects(
    authWrite('sessions', {}),
    (error) =>
      error instanceof AuthError && error.status === 409 && error.code === 'two_factor_required',
  );
  status = 401;
  await assert.rejects(
    authWrite('sessions', {}),
    (error) => error instanceof AuthError && error.status === 401 && error.code === undefined,
  );
  status = 409;
  code = 'other_conflict';
  await assert.rejects(authWrite('sessions', {}), (error) => error.code === undefined);
  code = 'two_factor_required';
  await assert.rejects(authWrite('registrations', {}), (error) => error.code === undefined);
});
