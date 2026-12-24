import { test, expect } from '@playwright/test';
import { randomUUID, createHmac } from 'node:crypto';
import { readFile, readdir } from 'node:fs/promises';
test.use({ locale: 'tr-TR' });
const mailbox = process.env.ACCOUNT_TEST_MAILBOX;
const backend = 'http://127.0.0.1:5081';
const auth = 'http://127.0.0.1:3101';
test.skip(!mailbox, 'Requires isolated Local email backend and separate auth app on 3101.');
async function message(email: string, purpose: string) {
  let found: { UserId: string; Token: string } | undefined;
  await expect
    .poll(
      async () => {
        for (const file of await readdir(mailbox!)) {
          if (!file.endsWith('.json')) continue;
          const value = JSON.parse(await readFile(mailbox + '/' + file, 'utf8'));
          if (value.Email === email && value.Purpose === purpose) {
            found = value;
            return true;
          }
        }
        return false;
      },
      { timeout: 15000 },
    )
    .toBe(true);
  return found!;
}
test('profile, WebP photo, email, password and session controls use the real API', async ({
  page,
  context,
}) => {
  test.setTimeout(90000);
  const request = context.request;
  const email = 'account-ui-' + randomUUID() + '@example.invalid';
  const password = 'Synthetic-initial-' + randomUUID();
  const changed = 'Synthetic-changed-' + randomUUID();
  expect(
    (
      await request.post(backend + '/auth/v1/registrations', {
        data: { email, password, firstName: 'Ada', lastName: 'Lovelace' },
      })
    ).status(),
  ).toBe(202);
  const confirmation = await message(email, 'confirmation');
  expect(
    (
      await request.post(backend + '/auth/v1/email-confirmations', {
        data: { userId: confirmation.UserId, token: confirmation.Token, password },
      })
    ).status(),
  ).toBe(204);
  async function login(address: string, secret: string, recoveryCode?: string) {
    const csrf = await request.get(backend + '/auth/v1/csrf');
    expect(
      (
        await request.post(backend + '/auth/v1/sessions', {
          data: { email: address, password: secret, recoveryCode },
          headers: { 'X-CSRF-Token': (await csrf.json()).token },
        })
      ).status(),
    ).toBe(204);
    await page.goto('/auth/login');
    await expect(page).toHaveURL('http://127.0.0.1:3202/');
  }
  await login(email, password);
  // The stored choice crosses app boundaries; automatic detection remains request-specific.
  await context.setExtraHTTPHeaders({ 'CF-IPCountry': 'TR' });
  await page.goto('/language');
  await expect(page.locator('html')).toHaveAttribute('lang', 'tr');
  await page.getByLabel('English', { exact: true }).check();
  await page.getByRole('button', { name: 'Dili kaydet', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Application language', exact: true }),
  ).toBeVisible();
  await expect(page.getByRole('status')).toHaveText('Your language preference has been saved.');
  await page.goto(auth + '/forgot-password');
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await expect(
    page.getByRole('heading', { name: 'Forgot your password?', exact: true }),
  ).toBeVisible();
  await page.goto('/language');
  await expect(page.getByLabel('English', { exact: true })).toBeChecked();
  await page.getByLabel('Automatic (IP country, then browser language)', { exact: true }).check();
  await page.getByRole('button', { name: 'Save language', exact: true }).click();
  await expect(page.locator('html')).toHaveAttribute('lang', 'tr');
  await context.setExtraHTTPHeaders({ 'CF-IPCountry': 'US' });
  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  await context.setExtraHTTPHeaders({ 'CF-IPCountry': 'XX', 'Accept-Language': 'tr-TR,en;q=0.5' });
  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('lang', 'tr');
  await page.getByLabel('Türkçe', { exact: true }).check();
  await page.getByRole('button', { name: 'Dili kaydet', exact: true }).click();
  await expect(page.getByRole('status')).toHaveText('Dil tercihiniz kaydedildi.');
  await page.goto('/');

  await page.getByRole('link', { name: 'Hesap ve profil', exact: false }).click();
  await expect(page.getByRole('heading', { name: 'Hesap ve profil ayarları' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Listele', exact: true })).toHaveCount(0);
  await expect(page.getByRole('textbox', { name: / ara$/ })).toHaveCount(0);
  const snapshot = await request.get('/api/account/profile');
  const oldEtag = snapshot.headers().etag;
  await page.getByLabel('Ad', { exact: true }).fill('Grace');
  await page.getByLabel('Soyad', { exact: true }).fill('Hopper');
  await page.getByLabel('Ülke / bölge', { exact: true }).selectOption('1700000001');
  await page.getByLabel('İl / birinci idari bölge', { exact: true }).selectOption('1700000003');
  await page.getByLabel('İlçe / ikinci idari bölge', { exact: true }).selectOption('1700000005');
  await page.getByRole('button', { name: 'Profili kaydet' }).click();
  await expect(page.getByRole('status')).toContainText('kaydedildi');
  await page.reload();
  await expect(page.getByLabel('Ad', { exact: true })).toHaveValue('Grace');
  await expect(page.getByLabel('İlçe / ikinci idari bölge', { exact: true })).toHaveValue(
    '1700000005',
  );
  expect(
    (
      await request.put('/api/account/profile', {
        data: { firstName: 'Stale', lastName: 'Data' },
        headers: { Origin: 'http://127.0.0.1:3202', 'X-Account-Request': '1', 'If-Match': oldEtag },
      })
    ).status(),
  ).toBe(412);
  const upload = page.waitForResponse(
    (response) =>
      response.url().endsWith('/api/account/profile/photo') &&
      response.request().method() === 'PUT',
  );
  await page.getByLabel('Profil fotoğrafı seç').setInputFiles({
    name: 'avatar.png',
    mimeType: 'image/png',
    buffer: Buffer.from(
      'iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAEElEQVR4nGNg6Pj/H4xhDABUAgoZf0QCbQAAAABJRU5ErkJggg==',
      'base64',
    ),
  });
  expect((await upload).status()).toBe(204);
  await expect(page.getByRole('img', { name: 'Profil fotoğrafınız' })).toBeVisible();
  const photo = await request.get('/api/account/profile/photo');
  expect(photo.status()).toBe(200);
  expect(photo.headers()['content-type']).toBe('image/webp');
  expect((await photo.body()).subarray(8, 12).toString()).toBe('WEBP');
  await page.getByRole('button', { name: 'Kaldır', exact: true }).click();
  await expect(page.getByRole('img', { name: 'Profil fotoğrafınız' })).toHaveCount(0);
  if (process.env.ACCOUNT_UI_PREVIEW_DIR) {
    await page.setViewportSize({ width: 1440, height: 1100 });
    await page.screenshot({
      path: process.env.ACCOUNT_UI_PREVIEW_DIR + '/account-profile.png',
      fullPage: true,
    });
    await page.setViewportSize({ width: 390, height: 844 });
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
      true,
    );
    await page.screenshot({
      path: process.env.ACCOUNT_UI_PREVIEW_DIR + '/account-profile-mobile.png',
      fullPage: true,
    });
  }
  await expect(page.getByRole('heading', { name: 'Hesap e-postası' })).toHaveCount(0);
  await page.goto('/security');
  await expect(page.getByRole('heading', { name: 'Hesap e-postası' })).toBeVisible();
  const nextEmail = 'changed-' + randomUUID() + '@example.invalid';
  await page.getByRole('button', { name: 'Değiştir', exact: true }).click();
  await page.getByLabel('Yeni e-posta adresi').fill(nextEmail);
  await page
    .getByRole('region', { name: 'Hesap e-postası' })
    .getByLabel('Mevcut şifre', { exact: true })
    .fill(password);
  const emailChange = page.waitForResponse((response) =>
    response.url().endsWith('/api/account/email-changes'),
  );
  await page.getByRole('button', { name: 'Doğrulama bağlantısı gönder' }).click();
  expect((await emailChange).status()).toBe(202);
  await expect(page.getByRole('status')).toContainText('doğrulama bağlantısı');
  const changeEmail = await message(nextEmail, 'email-change');
  expect(
    (
      await request.post(backend + '/auth/v1/email-changes/complete', {
        data: { userId: changeEmail.UserId, token: changeEmail.Token },
      })
    ).status(),
  ).toBe(204);
  await page.goto('/');
  await expect(page).toHaveURL(auth + '/signin');
  await login(nextEmail, password);
  await page.goto('/security');
  await page.getByLabel('Mevcut şifre', { exact: true }).fill(password);
  await page.getByLabel('Yeni şifre', { exact: true }).fill(changed);
  await page.getByLabel('Yeni şifreyi tekrar girin').fill('different-synthetic-password');
  await page.getByRole('button', { name: 'Şifreyi güncelle' }).click();
  await expect(page.locator('form [role=alert]')).toContainText('eşleşmiyor');
  await page.getByLabel('Yeni şifreyi tekrar girin').fill(changed);
  await page.getByRole('button', { name: 'Şifreyi güncelle' }).click();
  await expect(page.getByRole('status')).toContainText('tüm oturumlarınız kapatıldı');
  expect((await request.get('/api/account/profile')).status()).toBe(401);
  await login(nextEmail, changed);
  await page.goto('/sessions');
  await page.getByRole('button', { name: 'Hesabımı dondur', exact: true }).click();
  await page.getByLabel('Mevcut şifre', { exact: true }).fill(changed);
  await page.getByRole('checkbox').check();
  await page.getByRole('button', { name: 'Dondur ve çıkış yap', exact: true }).click();
  await expect(page).toHaveURL(auth + '/signin');
  await login(nextEmail, changed);
  await page.goto('/sessions');
  await page.getByRole('button', { name: 'Kalıcı silme talebi oluştur', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: '14 gün sonra kalıcı silme işlemini onaylayın' }),
  ).toBeVisible();
  await page.getByLabel('Mevcut şifre', { exact: true }).fill(changed);
  await page.getByRole('checkbox').check();
  await page
    .getByRole('button', { name: 'Silme talebini onayla ve çıkış yap', exact: true })
    .click();
  await expect(page).toHaveURL(auth + '/signin');
  await login(nextEmail, changed);
  const lifecycle = await request.get('/api/account/account');
  expect((await lifecycle.json()).deletionScheduledAt).toBeNull();
  await page.goto('/security');
  await page.getByRole('button', { name: 'İki adımlı doğrulamayı kur', exact: true }).click();
  await page.getByLabel('Mevcut şifre', { exact: true }).last().fill(changed);
  await page.getByRole('button', { name: 'Kurulum anahtarı oluştur', exact: true }).click();
  const key = await page.locator('code').textContent();
  await page.getByLabel('Mevcut şifre', { exact: true }).last().fill(changed);
  await page.getByLabel('Doğrulama kodu', { exact: true }).fill(totp(key!));
  await page.getByRole('button', { name: 'Doğrula ve etkinleştir', exact: true }).click();
  await expect(
    page.getByRole('list', { name: 'Kurtarma kodları' }).getByRole('listitem'),
  ).toHaveCount(10);
  const recovery = await page
    .getByRole('list', { name: 'Kurtarma kodları' })
    .getByRole('listitem')
    .first()
    .textContent();
  await login(nextEmail, changed, recovery!);
  await page.goto('/security');
  await expect(page.getByText('Etkin. Kalan kurtarma kodu: 9.', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Kurtarma kodlarını yenile', exact: true }).click();
  await page.getByLabel('Mevcut şifre', { exact: true }).last().fill(changed);
  await page.getByLabel('Doğrulama kodu', { exact: true }).fill(totp(key!, 1));
  await page.getByRole('button', { name: 'Yeni kurtarma kodları oluştur', exact: true }).click();
  const renewed = page.getByRole('list', { name: 'Kurtarma kodları' }).getByRole('listitem');
  await expect(renewed).toHaveCount(10);
  const firstRenewed = await renewed.nth(0).textContent();
  const secondRenewed = await renewed.nth(1).textContent();
  await login(nextEmail, changed, firstRenewed!);
  await page.goto('/security');
  await page.getByRole('button', { name: 'İki adımlı doğrulamayı kapat', exact: true }).click();
  await page.getByLabel('Mevcut şifre', { exact: true }).last().fill(changed);
  await page.getByLabel('Veya kurtarma kodu', { exact: true }).fill(secondRenewed!);
  await page.getByRole('button', { name: 'Doğrulamayı kapat ve çıkış yap', exact: true }).click();
  await expect(page.getByRole('status')).toContainText('tüm oturumlarınız kapatıldı');
  await login(nextEmail, changed);
  await page.goto('/sessions');
  await expect(page.getByText('Huzstudio oturumu ·', { exact: false })).toHaveCount(1);
  await page.getByRole('button', { name: 'Bu cihazdan çıkış yap', exact: true }).click();
  await page.getByRole('button', { name: 'Evet, kapat', exact: true }).click();
  await expect(page).toHaveURL(auth + '/signin');
  await login(nextEmail, changed);
  await page.goto('/');
  await page.getByRole('button', { name: 'Çıkış yap', exact: true }).click();
  await expect(page).toHaveURL(auth + '/signin');
  expect((await request.get('/api/account/profile')).status()).toBe(401);
  await login(nextEmail, changed);
  await page.goto('/sessions');
  await page.getByRole('button', { name: 'Tüm oturumları kapat ve çıkış yap' }).click();
  await page.getByRole('button', { name: 'Evet, kapat' }).click();
  await expect(page).toHaveURL(auth + '/signin');
  expect((await request.get('/api/account/profile')).status()).toBe(401);
});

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
