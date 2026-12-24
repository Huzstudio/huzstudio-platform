import { test, expect } from '@playwright/test';
const productId = '41000000-0000-4000-8000-000000000001';
const annualId = '41000000-0000-4000-8000-000000000002';
const discountId = '41000000-0000-4000-8000-000000000007';
async function login(page: import('@playwright/test').Page) {
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
}
test('Catalog pages use real authenticated BFF, show empty history and provider errors', async ({
  page,
}) => {
  test.skip(!process.env.DINE_ADMIN_TEST_ID, 'Requires disposable Dine/AdminApi fixture');
  await login(page);
  await page.goto('/billing/catalog-history');
  await expect(
    page.getByRole('heading', { name: 'Katalog işlem geçmişi', exact: true }),
  ).toBeVisible();
  await expect(page.getByText('Henüz katalog işlemi yok.', { exact: true })).toBeVisible();
  await page.goto('/billing/discounts');
  await expect(page.getByRole('heading', { name: 'İndirim kuponları', exact: true })).toBeVisible();
  await expect(
    page.getByRole('button', { name: 'Yeniden dene', exact: true }).first(),
  ).toBeVisible();
  await expect(page.getByRole('button', { name: 'Önizleme al', exact: true })).toBeDisabled();
});
test('Synthetic catalog UI validates preview, cancellation, lost-response replay and mobile themes', async ({
  page,
}) => {
  test.skip(
    !process.env.DINE_ADMIN_TEST_ID,
    'Requires disposable AdminApi login; provider responses are synthetic',
  );
  await login(page);
  const products = [
    {
      id: productId,
      period: 'monthly',
      name: 'Dine Pro aylık',
      description: 'Aylık abonelik',
      amount: 129900,
      currency: 'TRY',
    },
    {
      id: annualId,
      period: 'annual',
      name: 'Dine Pro yıllık',
      description: 'Yıllık abonelik',
      amount: 1299000,
      currency: 'TRY',
    },
  ];
  const submissions: Record<string, unknown>[] = [];
  let lastDraft: Record<string, unknown> = {};
  const discounts: Record<string, unknown>[] = [];
  await page.route('**/api/admin/v1/dine/billing/**', async (route) => {
    const path = new URL(route.request().url()).pathname;
    if (path.endsWith('/catalog/products'))
      return route.fulfill({ json: { items: products, checkedAt: new Date().toISOString() } });
    if (path.endsWith('/catalog/preview')) {
      lastDraft = route.request().postDataJSON();
      return route.fulfill({
        json: {
          token: 'synthetic-preview',
          action: lastDraft.action,
          before: null,
          after: {},
          expiresAt: new Date(Date.now() + 600000).toISOString(),
        },
      });
    }
    if (path.endsWith('/catalog/commands') && route.request().method() === 'POST') {
      const body = route.request().postDataJSON();
      submissions.push(body);
      if (submissions.length === 1) return route.abort('failed');
      discounts.push({
        id: discountId,
        name: lastDraft.name,
        code: lastDraft.code,
        type: 'percentage',
        basis_points: lastDraft.basisPoints,
        amounts: null,
        amount: null,
        currency: null,
        duration: 'once',
        duration_in_months: null,
        starts_at: null,
        ends_at: null,
        max_redemptions: 10,
        max_redemptions_per_customer: 1,
        redemptions_count: 0,
        periods: ['monthly', 'annual'],
      });
      return route.fulfill({
        json: {
          id: body.commandId,
          actor: 'synthetic-actor',
          action: body.action,
          reason: body.reason,
          targetId: null,
          period: null,
          status: 'completed',
          providerId: discountId,
          createdAt: new Date().toISOString(),
          completedAt: new Date().toISOString(),
        },
      });
    }
    if (path.endsWith('/catalog/commands'))
      return route.fulfill({ json: { items: [], page: 1, pages: 1, pending: false } });
    if (path.endsWith('/discounts'))
      return route.fulfill({
        json: { items: discounts, page: 1, pages: 1, checkedAt: new Date().toISOString() },
      });
    return route.continue();
  });
  await page.goto('/billing/discounts');
  await page.getByLabel('Kupon adı', { exact: true }).fill('Sonbahar kampanyası');
  await page.getByLabel('Kupon kodu (A-Z, 0-9, -)', { exact: true }).fill('SONBAHAR20');
  await page.getByLabel('Toplam kullanım sınırı (boş: sınırsız)').fill('10');
  await page.getByLabel('Müşteri başına sınır (boş: sınırsız)').fill('1');
  await page.getByLabel('İşlem gerekçesi').fill('Sentetik kampanya doğrulaması');
  await page.getByRole('button', { name: 'Önizleme al', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Onaylanacak değişiklik' })).toBeVisible();
  await expect(page.getByLabel('Kupon adı', { exact: true })).toBeDisabled();
  expect(lastDraft.basisPoints).toBe(2000);
  expect(lastDraft.periods).toEqual(['monthly', 'annual']);
  await page.getByRole('button', { name: 'Değişikliği uygula', exact: true }).click();
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).not.toBeVisible();
  expect(submissions).toHaveLength(0);
  await page.getByRole('button', { name: 'Değişikliği uygula', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Değişikliği uygula', exact: true })
    .click();
  await expect(
    page
      .getByRole('dialog')
      .getByText('İşlem tamamlanamadı. Sayfadaki hata mesajını kontrol edin.', { exact: true }),
  ).toBeVisible();
  await page.getByRole('dialog').getByRole('button', { name: 'Vazgeç' }).click();
  await expect(page.getByRole('dialog')).not.toBeVisible();
  await expect(
    page.getByRole('button', { name: 'Önizlemeden vazgeç', exact: true }),
  ).toBeDisabled();
  await page
    .getByRole('main')
    .getByRole('button', { name: 'Aynı işlemin sonucunu al', exact: true })
    .click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Aynı işlemin sonucunu al', exact: true })
    .click();
  await expect(page.getByText('Değişiklik tamamlandı:', { exact: false })).toBeVisible();
  expect(submissions).toHaveLength(2);
  expect(submissions[0]).toEqual(submissions[1]);
  await page.screenshot({ path: '/tmp/huzstudio-catalog-discounts-light.png', fullPage: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.screenshot({ path: '/tmp/huzstudio-catalog-discounts-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-catalog-discounts-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.goto('/billing/products');
  await page
    .getByRole('row')
    .filter({ hasText: 'Dine Pro aylık' })
    .getByRole('button', { name: 'Düzenle', exact: true })
    .click();
  await page.getByLabel('Yeni fiyat (TRY)').fill('1499');
  await page.getByLabel('İşlem gerekçesi').fill('Sentetik fiyat değişikliği');
  await page.getByRole('button', { name: 'Önizleme al', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Onaylanacak değişiklik' })).toBeVisible();
  expect(lastDraft.amountMinor).toBe(149900);
  expect(lastDraft.period).toBe('monthly');
  await page.screenshot({ path: '/tmp/huzstudio-catalog-products-mobile.png', fullPage: true });
  await page.getByRole('button', { name: 'Önizlemeden vazgeç', exact: true }).click();
  await expect(page.getByLabel('Yeni fiyat (TRY)')).toBeEnabled();
});
