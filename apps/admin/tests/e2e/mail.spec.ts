import { test, expect } from '@playwright/test';

test('Real mail center previews, schedules and cancels without exposing credentials', async ({
  page,
}, testInfo) => {
  test.skip(!process.env.ADMIN_ROOT_EMAIL, 'Requires the isolated PostgreSQL/backend fixture.');
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Mail merkezi', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Mail merkezi', exact: true })).toBeVisible();
  await expect(page.getByText('Yerel taşıyıcı · Dışarıya mail gönderilmez')).toBeVisible();
  for (const [mode, width] of [
    ['light', 1440],
    ['dark', 1440],
    ['dark', 390],
  ] as const) {
    await page
      .context()
      .addCookies([{ name: 'huzstudio-admin-theme', value: mode, domain: 'localhost', path: '/' }]);
    await page.setViewportSize({ width, height: 1000 });
    await page.reload();
    await expect(page.locator('html')).toHaveAttribute('data-mode', mode);
    await expect(page.getByRole('button', { name: 'Listeyi yenile' })).toBeVisible();
    await expect(page.getByRole('table')).toBeVisible();
    await page.screenshot({
      path: testInfo.outputPath(`mail-${mode}-${width}.png`),
      fullPage: true,
      animations: 'disabled',
    });
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(
      true,
    );
  }
  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.getByRole('tab', { name: 'Otomatik mailler', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Hesap güvenliği mailleri' })).toBeVisible();
  await page.getByRole('tab', { name: 'Yeni mail', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Yeni mail oluştur' })).toBeVisible();
  await page
    .locator(
      'button[role="checkbox"]:not([disabled]), input[type="checkbox"]:not([disabled]), [role="checkbox"]:not([aria-disabled="true"]):not([disabled])',
    )
    .first()
    .click();
  await expect(page.getByText('1 alıcı seçildi', { exact: true })).toBeVisible();
  const subject = 'Browser mail ' + Date.now();
  await page.getByLabel('Mail konusu', { exact: true }).fill(subject);
  await page
    .getByLabel('Mail içeriği', { exact: true })
    .fill('Yerel taşıyıcıyla güvenli operasyonel gönderim.');
  const scheduled = new Date(Date.now() + 3600000);
  const local = new Date(scheduled.getTime() - scheduled.getTimezoneOffset() * 60000)
    .toISOString()
    .slice(0, 16);
  await page.getByLabel('Planlanan gönderim zamanı (isteğe bağlı)', { exact: true }).fill(local);
  await page.getByRole('button', { name: 'Önizle ve devam et' }).click();
  await expect(page.getByRole('dialog')).toContainText(subject);
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toBeHidden();
  await page.getByRole('button', { name: 'Önizle ve devam et' }).click();
  await page.getByRole('button', { name: 'Gönderimi onayla', exact: true }).click();
  await expect(page.getByRole('dialog')).toBeHidden();
  const row = page.getByRole('row').filter({ hasText: subject });
  await expect(row).toBeVisible();
  await row.getByRole('button', { name: 'Ayrıntılar' }).click();
  await expect(page.getByRole('dialog')).toContainText('Kuyrukta');
  await expect(page.getByRole('dialog')).toBeVisible();
  await expect(page.getByRole('dialog')).toHaveCSS('opacity', '1');
  await page.screenshot({
    path: testInfo.outputPath('mail-detail-dark.png'),
    fullPage: true,
    animations: 'disabled',
  });
  await page.getByRole('button', { name: 'Gönderimi iptal et', exact: true }).click();
  await page
    .getByRole('dialog', { name: 'Bekleyen maili iptal et', exact: true })
    .getByRole('button', { name: 'Gönderimi iptal et', exact: true })
    .click();
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await expect(row).toBeHidden();
  expect(errors).toEqual([]);
});
