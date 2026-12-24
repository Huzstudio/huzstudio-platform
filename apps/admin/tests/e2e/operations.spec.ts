import { test, expect } from '@playwright/test';
test('Operations dashboard reads real health metrics logs resources databases and alert rules', async ({
  page,
}) => {
  test.skip(
    !process.env.ADMIN_ROOT_EMAIL || !process.env.Operations__GrafanaOrigin,
    'Requires the isolated telemetry/backend integration.',
  );
  test.setTimeout(120000);
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.name));
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.goto('/operations');
  await expect(page.getByRole('heading', { name: 'Servis sağlığı', exact: true })).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Sağlıklı', exact: true }).first()).toBeVisible();
  await expect(page.getByRole('heading', { name: 'İstek hızı', exact: true })).toBeVisible();
  await page.getByRole('tab', { name: 'Trafik ve performans', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'p99 yanıt süresi', exact: true })).toBeVisible();
  await expect(page.locator('canvas').first()).toBeVisible();
  await page.getByLabel('Zaman aralığı', { exact: true }).click();
  await page.getByRole('option', { name: 'Son 1 saat', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'p99 yanıt süresi', exact: true })).toBeVisible();
  await page.getByRole('tab', { name: 'CPU ve bellek', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Uygulama belleği', exact: true })).toBeVisible();
  await expect(page.getByText(/MiB$/).first()).toBeVisible();
  await expect(page.locator('canvas').first()).toBeVisible();
  await expect(page.getByRole('tab', { name: 'CPU ve bellek', exact: true })).toHaveAttribute(
    'aria-selected',
    'true',
  );
  await page.screenshot({ path: '/tmp/huzstudio-operations-resources-light.png', fullPage: true });
  await page.getByRole('tab', { name: 'Veritabanı', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'PostgreSQL ölçümleri', exact: true }),
  ).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Veritabanı boyutu', exact: true })).toBeVisible();
  await expect(page.locator('canvas').first()).toBeVisible();
  await page.getByRole('tab', { name: 'Loglar', exact: true }).click();
  await expect(
    page.getByRole('columnheader', { name: 'Operasyon kaydı', exact: true }),
  ).toBeVisible();
  await page.getByLabel('Log metninde ara').fill('no-such-synthetic-operational-message');
  const response = page.waitForResponse(
    (r) => r.url().includes('/api/admin/v1/operations/logs?') && r.url().includes('no-such'),
  );
  await page.getByRole('button', { name: 'Logları ara', exact: true }).click();
  expect((await response).status()).toBe(200);
  await expect(page.getByText('Seçili filtrelerde operasyon kaydı bulunamadı.')).toBeVisible();
  await page.getByRole('tab', { name: 'Uyarılar', exact: true }).click();
  await expect(page.getByRole('cell', { name: 'Yüksek CPU', exact: false })).toBeVisible();
  await expect(
    page.getByRole('columnheader', { name: 'Son değerlendirme', exact: true }),
  ).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-operations-alerts-light.png', fullPage: true });
  await page.getByRole('button', { name: 'Hesap menüsü' }).click();
  await page.getByRole('menuitem', { name: 'Görünüm', exact: true }).click();
  await page.getByRole('menuitemradio', { name: 'Koyu', exact: true }).click();
  await expect(page.getByRole('menu')).toHaveCount(0);
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.screenshot({ path: '/tmp/huzstudio-operations-alerts-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-operations-alerts-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(
    true,
  );
  await page.getByRole('tab', { name: 'CPU ve bellek', exact: true }).click();
  await expect(page.locator('canvas').first()).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-operations-resources-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(
    true,
  );
  expect(errors).toEqual([]);
});
