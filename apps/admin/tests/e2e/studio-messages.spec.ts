import { test, expect } from '@playwright/test';

test('Website submissions reach the protected Studio inbox', async ({ page, request }) => {
  test.skip(
    !process.env.ADMIN_ROOT_EMAIL ||
      !process.env.ADMIN_BASE_URL ||
      !!process.env.ADMIN_STAGING_ORIGIN,
    'Requires isolated local backend',
  );
  const email = 'studio-' + Date.now() + '@example.org';
  const response = await request.post(process.env.ADMIN_BASE_URL + '/admin/v1/studio/contact', {
    data: { language: 'tr', topic: 2, email, body: 'İletişim testi' },
  });
  expect(response.status()).toBe(204);
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.goto('/studio');
  await page.getByRole('link', { name: 'İletişim mesajları' }).click();
  const row = page.getByRole('row').filter({ hasText: email });
  await expect(row).toContainText('Teknik destek');
  await expect(row).toContainText('İletişim testi');
});
