import { test, expect, type Page, type APIRequestContext } from '@playwright/test';
import { readdir, readFile } from 'node:fs/promises';
import { randomUUID, createHmac } from 'node:crypto';

const mailbox = process.env.AUTH_TEST_MAILBOX;
const backend = process.env.AUTH_E2E_BACKEND ?? 'http://127.0.0.1:5081';
const origin = 'http://127.0.0.1:3101';
const account = 'http://127.0.0.1:3202/';
async function signOut(page: Page, request: APIRequestContext) {
  const csrf = await request.get(origin + '/api/auth/v1/csrf');
  const { token } = await csrf.json();
  const response = await request.delete(origin + '/api/auth/v1/sessions/current', {
    data: {},
    headers: { Origin: origin, 'X-CSRF-Token': token },
  });
  expect(response.status()).toBe(204);
  // Revocation must also close the already-open independent account session.
  await page.goto(account).catch((error: unknown) => {
    // The account session monitor may finish the expected sign-out redirect first.
    if (!String(error).includes('net::ERR_ABORTED')) throw error;
  });
  await expect(page).toHaveURL(origin + '/signin');
}

type Mail = { Email: string; UserId: string; Token: string; Purpose: string };
async function message(email: string, purpose: string) {
  let found: Mail | undefined;
  await expect
    .poll(
      async () => {
        for (const name of await readdir(mailbox!)) {
          if (!name.endsWith('.json')) continue;
          const mail = JSON.parse(await readFile(`${mailbox}/${name}`, 'utf8')) as Mail;
          if (mail.Email === email && mail.Purpose === purpose) {
            found = mail;
            return true;
          }
        }
        return false;
      },
      { timeout: 15000, message: 'A private local email should be delivered' },
    )
    .toBe(true);
  return found!;
}
async function openChallenge(page: Page, route: string, mail: Mail) {
  await page.goto(route);
  await page.evaluate(
    ({ route, userId, token }) => {
      window.history.replaceState(null, '', route + '#' + new URLSearchParams({ userId, token }));
      window.location.reload();
    },
    { route, userId: mail.UserId, token: mail.Token },
  );
  await expect
    .poll(() => new URL(page.url()).hash, {
      message: 'Email credentials must be removed from the visible URL',
    })
    .toBe('');
}
async function signIn(page: Page, email: string, password: string) {
  await page.goto('/signin');
  await page.getByLabel('Email', { exact: true }).fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Sign In', exact: true }).click();
}
function totp(secret: string, offset = 0) {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567';
  const bits = [...secret.replace(/=+$/, '')]
    .map((c) => alphabet.indexOf(c.toUpperCase()).toString(2).padStart(5, '0'))
    .join('');
  const key = Buffer.from(bits.match(/.{8}/g)!.map((byte) => Number.parseInt(byte, 2)));
  const counter = Buffer.alloc(8);
  counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30000) + offset));
  const digest = createHmac('sha1', key).update(counter).digest();
  const position = digest[digest.length - 1] & 15;
  return ((digest.readUInt32BE(position) & 0x7fffffff) % 1000000).toString().padStart(6, '0');
}
async function backendWrite(request: APIRequestContext, path: string, data: unknown) {
  const csrf = await request.get(`${backend}/auth/v1/csrf`);
  const { token } = await csrf.json();
  return request.post(`${backend}/auth/v1/${path}`, { data, headers: { 'X-CSRF-Token': token } });
}

test('real registration, confirmation, session, reset, TOTP and recovery flows', async ({
  page,
  context,
}) => {
  test.skip(!mailbox, 'An isolated Local-delivery backend and AUTH_TEST_MAILBOX are required.');
  const email = `auth-ui-${randomUUID()}@example.invalid`;
  const password = `Synthetic-initial-${randomUUID()}`;
  const changed = `Synthetic-changed-${randomUUID()}`;
  await page.goto(account);
  await expect(page).toHaveURL(origin + '/signin');
  await page.goto('/register');
  await page.getByLabel('First Name', { exact: true }).fill('Local');
  await page.getByLabel('Last Name', { exact: true }).fill('Test');
  await page.getByLabel('Email', { exact: true }).fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByLabel('Confirm Password', { exact: true }).fill('different-synthetic-password');
  await page.getByRole('button', { name: 'Create Account', exact: true }).click();
  await expect(page.locator('form [role="alert"]')).toContainText('passwords do not match');
  await page.getByLabel('Confirm Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Create Account', exact: true }).click();
  await expect(page).toHaveURL('/verification-email-sent');
  const verification = await message(email, 'confirmation');
  await signIn(page, email, password);
  await expect(page.locator('form [role="alert"]')).toContainText('invalid');
  await openChallenge(page, '/verify-email', verification);
  await expect(page.getByLabel('Account ID')).toHaveCount(0);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Verify Email', exact: true }).click();
  await expect(page).toHaveURL('/account-ready');
  await signIn(page, email, password);
  await expect(page).toHaveURL(account);
  await page.goto('/signin');
  await expect(page).toHaveURL(account);
  await page.reload();
  await expect(page).toHaveURL(account);
  const cookies = await context.cookies();
  const sessionCookies = cookies.filter(
    (cookie) => cookie.name === 'Huzstudio.Public.LocalSession',
  );
  const accountCookie = cookies.find((cookie) => cookie.name === 'Huzstudio.Account.Session');
  expect(accountCookie?.httpOnly).toBe(true);
  expect(accountCookie?.domain).toBe('127.0.0.1');
  expect(sessionCookies.length).toBe(1);
  expect(sessionCookies.every((cookie) => cookie.httpOnly)).toBe(true);
  await signOut(page, context.request);
  await context.addCookies(sessionCookies);
  expect((await context.request.get('/api/auth/v1/profile')).status()).toBe(401);
  await context.clearCookies();
  await page.goto('/forgot-password');
  await page.getByLabel('Email address', { exact: true }).fill(email);
  await page.getByRole('button', { name: 'Send Reset Link', exact: true }).click();
  await expect(page).toHaveURL('/check-email');
  const reset = await message(email, 'password-reset');
  await openChallenge(page, '/reset-password', reset);
  await page.getByLabel('New Password', { exact: true }).fill(changed);
  await page.getByLabel('Confirm New Password', { exact: true }).fill(changed);
  await page.getByRole('button', { name: 'Reset Password', exact: true }).click();
  await expect(page).toHaveURL('/password-updated');
  await signIn(page, email, password);
  await expect(page.locator('form [role="alert"]')).toContainText('invalid');
  await signIn(page, email, changed);
  await expect(page).toHaveURL(account);
  const setup = await backendWrite(context.request, 'mfa/setup', { currentPassword: changed });
  expect(setup.status()).toBe(200);
  const factor = await setup.json();
  const enabled = await backendWrite(context.request, 'mfa/enable', {
    currentPassword: changed,
    code: totp(factor.sharedKey),
  });
  expect(enabled.status()).toBe(200);
  const { recoveryCodes } = await enabled.json();
  await signIn(page, email, changed);
  await expect(page).toHaveURL('/two-factor');
  await page.getByLabel('Authentication Code').fill(totp(factor.sharedKey, 1));
  await page.getByRole('button', { name: 'Verify and Sign In', exact: true }).click();
  await expect(page).toHaveURL(account);
  await signOut(page, context.request);
  await signIn(page, email, changed);
  await page.getByRole('link', { name: 'Use a recovery code', exact: true }).click();
  await page.getByLabel('Recovery Code', { exact: true }).fill(recoveryCodes[0]);
  await page.getByRole('button', { name: 'Verify and Sign In', exact: true }).click();
  await expect(page).toHaveURL(account);
  await signOut(page, context.request);
  await signIn(page, email, changed);
  await page.getByRole('link', { name: 'Use a recovery code', exact: true }).click();
  await page.getByLabel('Recovery Code', { exact: true }).fill(recoveryCodes[0]);
  await page.getByRole('button', { name: 'Verify and Sign In', exact: true }).click();
  await expect(page.locator('form [role="alert"]')).toContainText('invalid');
  await page.reload();
  await expect(page).toHaveURL('/signin');
});

test('BFF rejects cross-origin writes, arbitrary paths and oversized bodies', async ({
  request,
}) => {
  expect(
    (
      await request.post('/api/auth/v1/sessions', {
        data: {},
        headers: { Origin: 'https://untrusted.example' },
      })
    ).status(),
  ).toBe(403);
  expect(
    (
      await request.post('/api/auth/v1/admin-auth/v1/sessions', {
        data: {},
        headers: { Origin: origin },
      })
    ).status(),
  ).toBe(404);
  expect(
    (
      await request.post('/api/auth/v1/sessions', {
        data: { value: 'a'.repeat(17000) },
        headers: { Origin: origin },
      })
    ).status(),
  ).toBe(413);
  expect(
    (
      await request.post('/api/auth/v1/sessions', { data: {}, headers: { Origin: origin } })
    ).status(),
  ).toBe(400);
  expect((await request.get('/api/auth/v1/profile')).status()).toBe(401);
});

test('authorization bridge rejects unregistered clients and redirects', async ({ request }) => {
  const params = new URLSearchParams({
    client_id: 'huzstudio-account',
    redirect_uri: 'https://untrusted.example/callback',
    response_type: 'code',
    scope: 'openid huzstudio.profile huzstudio.account',
    state: 's'.repeat(43),
    nonce: 'n'.repeat(43),
    code_challenge: 'c'.repeat(43),
    code_challenge_method: 'S256',
  });
  expect((await request.get('/authorize?' + params, { maxRedirects: 0 })).status()).toBe(400);
  params.set('redirect_uri', 'http://127.0.0.1:3202/auth/callback');
  params.set('client_id', 'admin');
  expect((await request.get('/authorize?' + params, { maxRedirects: 0 })).status()).toBe(400);
});
