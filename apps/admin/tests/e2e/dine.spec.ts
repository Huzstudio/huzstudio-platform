import { test, expect } from '@playwright/test';
test('Dine businesses, detail, issues and themes use the real management backend', async ({
  page,
}) => {
  test.skip(!process.env.DINE_ADMIN_TEST_ID, 'Requires isolated Dine + Admin backend fixture.');
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.goto('/dine/businesses');
  await expect(page.getByRole('heading', { name: 'Dine işletmeleri', exact: true })).toBeVisible();
  await expect(
    page.getByRole('cell', { name: 'Admin test restoranı 1', exact: true }),
  ).toBeVisible();
  await page.getByLabel('İşletme adı', { exact: true }).fill('restoranı 1');
  await page.getByRole('button', { name: 'Ara', exact: true }).click();
  await expect(page.getByRole('cell', { name: 'Admin test restoranı 2', exact: true })).toHaveCount(
    0,
  );
  await expect(
    page.getByRole('cell', { name: 'Admin test restoranı 1', exact: true }),
  ).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-dine-list-light.png', fullPage: true });
  await page.getByRole('link', { name: 'Admin test restoranı 1', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Admin test restoranı 1', exact: true }),
  ).toBeVisible();
  await expect(
    page.getByRole('cell', { name: 'Ödeme durumunu kontrol edin', exact: true }),
  ).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-dine-detail-light.png', fullPage: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await expect(page.locator('[data-sidebar="menu-button"]').first()).toHaveCSS(
    'color',
    await page.locator('body').evaluate((el) => getComputedStyle(el).color),
  );
  await page.screenshot({ path: '/tmp/huzstudio-dine-detail-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-dine-detail-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(
    true,
  );
  await page.goto('/dine/issues');
  await expect(page.getByRole('heading', { name: 'Dine sorunları', exact: true })).toBeVisible();
  await expect(
    page.getByRole('cell', { name: 'Admin test restoranı 1', exact: true }),
  ).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-dine-issues-mobile.png', fullPage: true });
  await page.getByLabel('İşletme adı', { exact: true }).fill('bulunmayan-isletme');
  await page.getByRole('button', { name: 'Ara', exact: true }).click();
  await expect(
    page.getByText('Bu sayfada kontrol gerektiren işletme yok. Varsa sonraki sayfaya devam edin.'),
  ).toBeVisible();
});
