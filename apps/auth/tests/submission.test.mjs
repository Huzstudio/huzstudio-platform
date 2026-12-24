import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  credentialsFrom,
  parseChallenge,
  submission,
  FormError,
} from '../src/lib/auth/submission.ts';
const password = 'Synthetic-password-123!';
const fields = (values) => {
  const data = new FormData();
  for (const [key, value] of Object.entries(values)) data.set(key, value);
  return data;
};
test('registration maps exact API fields and rejects mismatched passwords', () => {
  const data = fields({
    email: ' person@example.invalid ',
    password,
    confirmPassword: password,
    firstName: ' Ada ',
    lastName: ' Test ',
  });
  const request = submission('register', data, null, null);
  assert.equal(request.path, 'registrations');
  assert.equal(request.payload.email, 'person@example.invalid');
  assert.equal(request.payload.firstName, 'Ada');
  data.set('confirmPassword', 'different');
  assert.throws(() => submission('register', data, null, null), /do not match/);
  assert.throws(() => credentialsFrom(fields({ email: 'a@b.test', password: 'short' })));
});
test('verification fragments roundtrip reserved token characters without query redirects', () => {
  const userId = '11111111-1111-1111-1111-111111111111';
  const token = 'synthetic+reserved/=characters&';
  const link = parseChallenge('#' + new URLSearchParams({ userId, token }));
  assert.deepEqual(link, { userId, token });
  assert.equal(parseChallenge('#userId=bad&token=value'), null);
  const request = submission('verify', fields({ password }), null, link);
  assert.deepEqual(request.payload, { userId, token, password });
  assert.equal(request.next, '/account-ready');
});
test('MFA uses in-memory credentials and the correct backend factor field', () => {
  const credentials = { email: 'person@example.invalid', password };
  assert.throws(() =>
    submission('two-factor', fields({ authenticationCode: '123456' }), null, null),
  );
  const request = submission(
    'two-factor',
    fields({ authenticationCode: '123456' }),
    credentials,
    null,
  );
  assert.equal(request.payload.twoFactorCode, '123456');
  assert.equal('recoveryCode' in request.payload, false);
  const recovery = submission(
    'recovery',
    fields({ recoveryCode: 'A'.repeat(32) }),
    credentials,
    null,
  );
  assert.equal(recovery.payload.recoveryCode, 'A'.repeat(32));
});
test('password reset cannot proceed without a valid challenge or matching password', () => {
  assert.throws(() =>
    submission(
      'reset',
      fields({ newPassword: password, confirmNewPassword: password }),
      null,
      null,
    ),
  );
  assert.throws(() =>
    submission('reset', fields({ newPassword: password, confirmNewPassword: 'different' }), null, {
      userId: 'test',
      token: 'test',
    }),
  );
});

test('existing short legacy passwords can sign in while registration retains the current minimum', () => {
  const data = fields({ email: 'legacy@example.invalid', password: 'Short!9' });
  assert.equal(submission('login', data, null, null).payload.password, 'Short!9');
  assert.throws(() => submission('register', data, null, null), FormError);
});
