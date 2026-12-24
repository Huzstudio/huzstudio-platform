import { test, expect } from '@playwright/test';
import { readFile, readdir } from 'node:fs/promises';
import { join } from 'node:path';
import { createHmac } from 'node:crypto';
test.use({ screenshot: 'off' });
function totp(secret: string) {
  const alphabet = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567';
  let bits = '';
  for (const char of secret.toUpperCase().replaceAll(' ', ''))
    bits += alphabet.indexOf(char).toString(2).padStart(5, '0');
  const bytes = [];
  for (let i = 0; i + 8 <= bits.length; i += 8) bytes.push(parseInt(bits.slice(i, i + 8), 2));
  const counter = Buffer.alloc(8);
  counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30000)));
  const digest = createHmac('sha1', Buffer.from(bytes)).update(counter).digest();
  const offset = digest[19] & 15;
  return ((digest.readUInt32BE(offset) & 0x7fffffff) % 1000000).toString().padStart(6, '0');
}
test('Real backend: public profile, access, organizations, products, operations and own MFA', async ({
  page,
  request,
}) => {
  test.skip(!process.env.ADMIN_ROOT_EMAIL, 'Requires isolated backend integration.');
  test.setTimeout(120000);
  const password = 'Browser-public9!long-password';
  const email = 'panel' + Date.now() + '@example.invalid';
  const register = await request.post(process.env.PUBLIC_BASE_URL + '/auth/v1/registrations', {
    data: { email, password, firstName: 'Panel', lastName: 'User' },
  });
  expect(register.status()).toBe(202);
  let confirmation: { UserId: string; Token: string } | undefined;
  await expect
    .poll(
      async () => {
        for (const file of await readdir(
          join(process.env.PUBLIC_LOCAL_DELIVERY_ROOT!, 'mailbox'),
        )) {
          const message = JSON.parse(
            await readFile(join(process.env.PUBLIC_LOCAL_DELIVERY_ROOT!, 'mailbox', file), 'utf8'),
          );
          if (message.Email === email) {
            confirmation = message;
            return true;
          }
        }
        return false;
      },
      { timeout: 15000 },
    )
    .toBe(true);
  const confirm = await request.post(process.env.PUBLIC_BASE_URL + '/auth/v1/email-confirmations', {
    data: { userId: confirmation!.UserId, token: confirmation!.Token, password },
  });
  expect(confirm.status()).toBe(204);
  async function login(recoveryCode?: string) {
    await page.goto('/login');
    await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
    await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
    if (recoveryCode) {
      await page.getByRole('checkbox', { name: 'İki adımlı doğrulama kullanıyorum' }).check();
      await page.getByLabel('Doğrulama yöntemi').click();
      await page.getByRole('option', { name: 'Kurtarma kodu', exact: true }).click();
      await page.getByLabel('Kurtarma kodu', { exact: true }).fill(recoveryCode);
    }
    await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
    await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  }
  async function approve(label: string) {
    await page.getByRole('button', { name: label, exact: true }).click();
    await page.getByRole('dialog').getByRole('button', { name: label, exact: true }).click();
    await expect(page.getByRole('dialog')).toBeHidden();
  }
  await login();
  await page.goto('/users/' + confirmation!.UserId + '/security');
  await expect(
    page.getByRole('heading', { name: 'Kullanıcı güvenliği', exact: true }),
  ).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Doğrulandı', exact: true })).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-user-security-light.png', fullPage: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.screenshot({ path: '/tmp/huzstudio-user-security-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-user-security-mobile.png', fullPage: true });
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.emulateMedia({ colorScheme: 'light' });
  await page.goto('/users/' + confirmation!.UserId + '/media');
  await expect(page.getByText('Profil görseli bulunmuyor.', { exact: true })).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-user-media-light.png', fullPage: true });
  await page.goto('/users/' + confirmation!.UserId);
  await expect(page.getByRole('heading', { name: 'Kullanıcı ayrıntısı' })).toBeVisible();
  await page.getByLabel('İsim', { exact: true }).fill('Updated');
  await page.getByLabel('Ülke / bölge').click();
  await page.getByRole('option', { name: 'Test Country', exact: true }).click();
  await page.getByLabel('İdari alan (ADM1)').click();
  await page.getByRole('option', { name: 'Test Region', exact: true }).click();
  await page.getByLabel('İdari alt alan (ADM2)').click();
  await page.getByRole('option', { name: 'Test District', exact: true }).click();
  const profileSaved = page.waitForResponse(
    (response) => response.url().endsWith('/profile') && response.request().method() === 'PUT',
  );
  await page.getByRole('button', { name: 'Profili kaydet' }).click();
  expect((await profileSaved).status()).toBe(204);
  await expect(page.getByLabel('İsim', { exact: true })).toHaveValue('Updated');
  await page.reload();
  await expect(page.getByLabel('İsim', { exact: true })).toHaveValue('Updated');
  await page.getByRole('button', { name: 'Erişimi kapat', exact: true }).click();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(page.getByRole('button', { name: 'Erişimi aç', exact: true })).toHaveCount(0);
  const statusPath = '**/api/admin/v1/users/' + confirmation!.UserId + '/status';
  await page.route(statusPath, (route) =>
    route.fulfill({ status: 412, contentType: 'application/json', body: '{}' }),
  );
  await page.getByRole('button', { name: 'Erişimi kapat', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Erişimi kapat', exact: true })
    .click();
  await expect(page.getByRole('dialog')).toBeVisible();
  await expect(
    page.getByText('İşlem tamamlanamadı. Sayfadaki hata mesajını kontrol edin.', { exact: true }),
  ).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toBeHidden();
  await page.unroute(statusPath);
  await approve('Erişimi kapat');
  await expect(page.getByRole('button', { name: 'Erişimi aç', exact: true })).toBeVisible();
  await approve('Erişimi aç');
  await expect(page.getByRole('button', { name: 'Erişimi kapat', exact: true })).toBeVisible();
  await approve('Tüm oturumları kapat');
  const productId = 'panel-' + Date.now();
  await page.goto('/products/new');
  await page.getByLabel('Ürün kimliği', { exact: true }).fill(productId);
  await page.getByLabel('Ürün adı', { exact: true }).fill('Panel test product');
  await page.getByRole('button', { name: 'Ürünü kaydet' }).click();
  await expect(page).toHaveURL(/\/products$/);
  await page.getByRole('link', { name: 'Panel test product', exact: true }).click();
  await page.getByLabel('Ürün adı', { exact: true }).fill('Updated panel product');
  await page.getByRole('button', { name: 'Ürünü kaydet' }).click();
  await expect(page.getByRole('heading', { name: 'Updated panel product' })).toBeVisible();
  await page.goto('/organizations/new');
  await page.getByLabel('Organizasyon adı').fill('Panel test organization');
  await page.getByLabel('Kullanıcı ara (e-posta başlangıcı)').fill(email);
  await page.getByRole('button', { name: 'Kullanıcıları ara', exact: true }).click();
  await page.getByLabel('Doğrulanmış etkin kullanıcı').click();
  await page.getByRole('option', { name: email, exact: true }).click();
  await page.getByRole('button', { name: 'Organizasyonu oluştur' }).click();
  await expect(page).toHaveURL(/\/organizations$/);
  await page.getByRole('link', { name: 'Panel test organization', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Üyeliği kaldır', exact: true })).toBeDisabled();
  await page.getByLabel('Etkin ürün', { exact: true }).click();
  await page.getByRole('option', { name: 'Updated panel product', exact: true }).click();
  await page.getByRole('button', { name: 'Ürün erişimi ver', exact: true }).click();
  await expect(
    page.getByRole('cell', { name: 'Updated panel product', exact: true }),
  ).toBeVisible();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.locator('#main').evaluate((element) => {
    element.scrollTop = 0;
  });
  await page.screenshot({ path: '/tmp/huzstudio-organizations-light.png', fullPage: true });
  await page.getByRole('button', { name: 'Hesap menüsü' }).click();
  await page.getByRole('menuitem', { name: 'Görünüm', exact: true }).click();
  await page.getByRole('menuitemradio', { name: 'Koyu', exact: true }).click();
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await expect(page.getByRole('menu')).toHaveCount(0);
  await page.screenshot({ path: '/tmp/huzstudio-organizations-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-organizations-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(
    true,
  );
  await approve('Erişimi kaldır');
  await expect(page.getByRole('cell', { name: 'Updated panel product', exact: true })).toHaveCount(
    0,
  );
  const operationalStatuses: number[] = [];
  page.on('response', (response) => {
    if (response.url().includes('/api/admin/v1/operations/'))
      operationalStatuses.push(response.status());
  });
  await page.goto('/operations');
  await expect.poll(() => operationalStatuses.length).toBe(3);
  expect(operationalStatuses).not.toContain(429);
  await expect(page.getByRole('heading', { name: 'Operasyon', exact: true })).toBeVisible();
  // verify-identity.py wires metrics only when the operator exports the telemetry settings.
  if (process.env.Operations__TelemetryEnabled === 'true' && process.env.Operations__GrafanaOrigin)
    await expect(page.getByRole('heading', { name: 'İstek hızı', exact: true })).toBeVisible();
  await expect(
    page
      .getByText(/Henüz ölçüm yok|Örnek zamanı:|Servis yanıtı alınamadı|İşlem tamamlanamadı/)
      .first(),
  ).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-operations-mobile.png', fullPage: true });
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.goto('/security');
  await expect(page.getByText('MFA kapalı', { exact: false })).toBeVisible();
  await page.getByLabel('Mevcut parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Kurulumu başlat' }).click();
  const sharedKey = await page.getByTestId('mfa-shared-key').innerText();
  await page.getByLabel('Mevcut parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByLabel('Doğrulayıcı kodu', { exact: true }).fill(totp(sharedKey));
  await approve('MFA etkinleştir');
  await expect(page.getByRole('heading', { name: 'Kurtarma kodları', exact: true })).toBeVisible();
  const codes = await page.getByTestId('recovery-codes').locator('li').allTextContents();
  expect(codes).toHaveLength(10);
  await page.getByRole('button', { name: 'Kodları kaydettim, girişe dön' }).click();
  await login(codes[0]);
  await page.goto('/security');
  await expect(page.getByText('MFA etkin', { exact: false })).toBeVisible();
  await page.getByLabel('Doğrulama yöntemi').click();
  await page.getByRole('option', { name: 'Kurtarma kodu', exact: true }).click();
  await page.getByLabel('Mevcut parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByLabel('Kurtarma kodu', { exact: true }).fill(codes[1]);
  await approve('MFA kapat');
  await expect(page.getByRole('heading', { name: 'MFA ayarlandı' })).toBeVisible();
  await page.getByRole('button', { name: 'Girişe dön', exact: true }).click();
  await login();
});
