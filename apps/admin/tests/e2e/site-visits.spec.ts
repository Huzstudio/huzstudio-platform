import { createHash, createHmac, randomUUID } from 'node:crypto';
import { test, expect } from '@playwright/test';

test('site visits use the real signed backend, filters and responsive themes', async ({
  page,
  request,
}) => {
  test.skip(!process.env.SITE_VISITS_TEST_KEY, 'Requires isolated identity fixture.');
  const body = JSON.stringify({
    id: randomUUID(),
    site: 'auth',
    countryCode: 'TR',
    ipAddress: '192.0.2.42',
    route: '/signin',
    userAgent: 'Synthetic Browser Chrome/100 (Windows)',
  });
  const time = Math.floor(Date.now() / 1000).toString();
  const signature = createHmac('sha256', Buffer.from(process.env.SITE_VISITS_TEST_KEY!, 'base64'))
    .update(
      'huzstudio-site-visit.v1\n' +
        time +
        '\n' +
        createHash('sha256').update(body).digest('hex').toUpperCase(),
    )
    .digest('hex');
  const seeded = await request.post(process.env.ADMIN_BASE_URL + '/admin/v1/site-visits/ingest', {
    data: body,
    headers: {
      'Content-Type': 'application/json',
      'X-Visit-Time': time,
      'X-Visit-Signature': signature,
    },
  });
  expect(seeded.status()).toBe(204);
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Site ziyaretleri', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Site ziyaretleri', exact: true })).toBeVisible();
  await expect(page.getByRole('cell', { name: '192.0.2.42', exact: true })).toBeVisible();
  await expect(
    page.getByRole('columnheader', { name: 'Ülke (IP tahmini)', exact: true }),
  ).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Türkiye (TR)', exact: true })).toBeVisible();
  await page.getByLabel('Site (auth, account veya dine)').fill('auth');
  await page.getByLabel('IP adresi').fill('192.0.2.42');
  await page.getByRole('button', { name: 'Filtrele', exact: true }).click();
  await expect(page.getByRole('cell', { name: 'auth.huzstudio.com', exact: true })).toBeVisible();
  for (const theme of ['light', 'dark'] as const) {
    await page.emulateMedia({ colorScheme: theme });
    await expect(page.locator('html')).toHaveAttribute('data-mode', theme);
    await page.screenshot({ path: '/tmp/huzstudio-site-visits-' + theme + '.png', fullPage: true });
  }
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-site-visits-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.getByLabel('IP adresi').fill('192.0.2.99');
  await page.getByRole('button', { name: 'Filtrele', exact: true }).click();
  await expect(
    page.getByText('Seçilen filtrelerde ziyaret kaydı bulunamadı.', { exact: true }),
  ).toBeVisible();
  await page.getByLabel('IP adresi').fill('invalid');
  await page.getByRole('button', { name: 'Filtrele', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Yeniden dene', exact: true })).toBeVisible();
});
