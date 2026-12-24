import { test, expect } from '@playwright/test';

test('Appearance options persist across reloads, routes and tabs', async ({ page, context }) => {
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.name));
  await page.emulateMedia({ colorScheme: 'light' });
  await page.goto('/login');
  await expect(page.locator('html')).toHaveAttribute('data-theme-preference', 'system');
  await page.getByRole('button', { name: 'Görünüm', exact: true }).click();
  await expect(page.getByRole('menuitemradio', { name: 'Sistem', exact: true })).toHaveAttribute(
    'aria-checked',
    'true',
  );
  await page.getByRole('menuitemradio', { name: 'Koyu', exact: true }).click();
  await expect(page.getByRole('menuitemradio', { name: 'Koyu', exact: true })).toBeHidden();
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await expect(page.locator('html')).toHaveCSS('color-scheme', 'dark');
  expect(
    (await context.cookies()).find((cookie) => cookie.name === 'huzstudio-admin-theme')?.value,
  ).toBe('dark');
  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.goto('/forgot-password');
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  const tab = await context.newPage();
  await tab.goto('/login');
  await expect(tab.locator('html')).toHaveAttribute('data-mode', 'dark');
  await tab.close();
  await page.getByRole('button', { name: 'Görünüm', exact: true }).click();
  await page.getByRole('menuitemradio', { name: 'Açık', exact: true }).click();
  await expect(page.getByRole('menuitemradio', { name: 'Açık', exact: true })).toBeHidden();
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'light');
  await expect(page.locator('html')).toHaveCSS('color-scheme', 'light');
  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('data-theme-preference', 'light');
  expect(errors).toEqual([]);
});

test('System theme follows OS changes but explicit themes remain stable', async ({ page }) => {
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.goto('/login');
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  const darkBackground = await page
    .locator('body')
    .evaluate((body) => getComputedStyle(body).backgroundColor);
  await page.emulateMedia({ colorScheme: 'light' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'light');
  const lightBackground = await page
    .locator('body')
    .evaluate((body) => getComputedStyle(body).backgroundColor);
  expect(lightBackground).not.toBe(darkBackground);
  await page.getByRole('button', { name: 'Görünüm', exact: true }).click();
  await page.getByRole('menuitemradio', { name: 'Koyu', exact: true }).click();
  await expect(page.getByRole('menuitemradio', { name: 'Koyu', exact: true })).toBeHidden();
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.emulateMedia({ colorScheme: 'light' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.getByRole('button', { name: 'Görünüm', exact: true }).click();
  await page.getByRole('menuitemradio', { name: 'Sistem', exact: true }).click();
  await expect(page.getByRole('menuitemradio', { name: 'Sistem', exact: true })).toBeHidden();
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'light');
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('data-theme-preference', 'system');
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
});

test('Saved explicit theme is rendered by the server before client JavaScript', async ({
  browser,
  baseURL,
}) => {
  const context = await browser.newContext({ javaScriptEnabled: false });
  await context.addCookies([{ name: 'huzstudio-admin-theme', value: 'dark', url: baseURL! }]);
  const page = await context.newPage();
  await page.goto(baseURL! + '/login');
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await expect(page.locator('html')).toHaveCSS('color-scheme', 'dark');
  await context.close();
});

test('Malformed saved preference falls back to the system setting', async ({
  page,
  context,
  baseURL,
}) => {
  await context.addCookies([{ name: 'huzstudio-admin-theme', value: 'invalid', url: baseURL! }]);
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.goto('/login');
  await expect(page.locator('html')).toHaveAttribute('data-theme-preference', 'system');
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
});
