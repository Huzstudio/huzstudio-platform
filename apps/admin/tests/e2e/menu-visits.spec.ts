import { test, expect } from '@playwright/test';
test('menu visits and permanent totals use the real authorized backend on desktop and mobile', async ({
  page,
}) => {
  test.skip(!process.env.DINE_ADMIN_TEST_ID, 'Requires isolated Dine/Admin PostgreSQL fixtures.');
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.goto('/dine/visits');
  await expect(page.getByRole('heading', { name: 'Menü ziyaretleri', exact: true })).toBeVisible();
  await expect(
    page.getByRole('columnheader', { name: 'Son ziyaret tarihi (İstanbul)' }),
  ).toBeVisible();
  await expect(page.getByRole('columnheader', { name: 'Ziyaretçi sayısı / 30 gün' })).toBeVisible();
  await expect(page.getByRole('columnheader', { name: 'IP', exact: true })).toHaveCount(0);
  await page.screenshot({ path: '/tmp/huzstudio-menu-summary-light.png', fullPage: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.screenshot({ path: '/tmp/huzstudio-menu-summary-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-menu-summary-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.emulateMedia({ colorScheme: 'light' });
  await page.locator('tbody button').first().click();
  await expect(page.getByRole('cell', { name: 'Safari / iOS', exact: true })).toHaveCount(2);
  await expect(page.getByRole('columnheader', { name: 'IP', exact: true })).toHaveCount(0);
  await page.getByRole('button', { name: 'aaaaaaaaaaaa', exact: true }).first().click();
  await expect(page.getByRole('cell', { name: 'Safari / iOS', exact: true })).toHaveCount(2);
  await expect(page.getByRole('columnheader', { name: 'IP', exact: true })).toHaveCount(0);
  await page.screenshot({ path: '/tmp/huzstudio-menu-visits-light.png', fullPage: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.screenshot({ path: '/tmp/huzstudio-menu-visits-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-menu-visits-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.getByRole('button', { name: 'Menülere dön', exact: true }).click();
  await expect(page.getByRole('columnheader', { name: 'Ziyaretçi sayısı / 30 gün' })).toBeVisible();
  await page.getByLabel('İşletme domaini').fill('missing-dine.huzstudio.com');
  await page.getByRole('button', { name: 'Filtrele', exact: true }).click();
  await expect(page.getByText('Henüz görüntülenme kaydedilmedi.', { exact: true })).toBeVisible();
});
