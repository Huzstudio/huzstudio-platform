import { test, expect } from '@playwright/test';
test('Real backend billing list, filters, owners, detail, errors and mobile themes', async ({
  page,
}) => {
  test.skip(!process.env.DINE_ADMIN_TEST_ID, 'Requires isolated billing fixture');
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.goto('/billing/subscriptions');
  await expect(
    page.getByRole('cell', { name: 'Admin test restoranı 1', exact: true }),
  ).toBeVisible();
  await expect(
    page.getByRole('cell', { name: 'Admin test restoranı 2', exact: true }),
  ).toBeVisible();
  await expect(page.getByText('Sahip bilgisi alınamadı', { exact: true })).toHaveCount(0);
  await expect(page.getByRole('cell', { name: 'Pro', exact: true })).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Free', exact: true })).toBeVisible();
  await page.getByLabel('Erişim', { exact: true }).click();
  await page.getByRole('option', { name: 'Pro', exact: true }).click();
  await expect(page.getByRole('cell', { name: 'Admin test restoranı 2', exact: true })).toHaveCount(
    0,
  );
  await expect(
    page.getByRole('cell', { name: 'Admin test restoranı 1', exact: true }),
  ).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-billing-subscriptions-light.png', fullPage: true });
  await page.getByRole('link', { name: 'Admin test restoranı 1', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Admin test restoranı 1 — abonelik', exact: true }),
  ).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Yıllık', exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Önizleme al', exact: true })).toBeDisabled();
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.screenshot({ path: '/tmp/huzstudio-billing-detail-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-billing-detail-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.goto('/billing/settings');
  await expect(page.getByRole('heading', { name: 'Ödeme altyapısı', exact: true })).toBeVisible();
  await expect(page.getByRole('cell', { name: 'unconfigured', exact: true })).toBeVisible();
  await page.goto('/billing/orders');
  await expect(
    page.getByRole('heading', { name: 'Ödemeler ve iadeler', exact: true }),
  ).toBeVisible();
  await expect(page.getByRole('button', { name: 'Yeniden dene', exact: true })).toBeVisible();
});
