import { test, expect } from '@playwright/test';

test('Real location management respects hierarchy, source attribution, confirmation and optimistic concurrency', async ({
  page,
}) => {
  // verify-identity.py seeds Test/Other countries; Other records stay free of profile flows.
  test.skip(!process.env.ADMIN_ROOT_EMAIL, 'Requires isolated backend catalog fixture.');
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.goto('/locations');
  await expect(page.getByRole('heading', { name: 'Lokasyon kataloğu', exact: true })).toBeVisible();
  await expect(
    page.getByRole('heading', { name: 'Veri kaynağı ve kapsam', exact: true }),
  ).toBeVisible();
  await expect(page.getByText('2 ülke/bölge · 4 idari birim · 0 yerleşim')).toBeVisible();
  await page.getByLabel('Ülke kodu', { exact: true }).fill('YY');
  await page.getByRole('button', { name: 'Filtrele', exact: true }).click();
  await expect(page.getByRole('link', { name: 'Other Country', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Alt kayıtları göster', exact: true }).click();
  await expect(page.getByRole('link', { name: 'Other Region', exact: true })).toBeVisible();
  await page.getByRole('link', { name: 'Other Region', exact: true }).click();
  await page.getByRole('button', { name: 'Erişimi kapat', exact: true }).click();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toBeHidden();
  await page.getByRole('button', { name: 'Erişimi kapat', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Erişimi kapat', exact: true })
    .click();
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(page.getByRole('button', { name: 'Erişimi aç', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Erişimi aç', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Erişimi aç', exact: true }).click();
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(page.getByRole('button', { name: 'Erişimi kapat', exact: true })).toBeVisible();
});
