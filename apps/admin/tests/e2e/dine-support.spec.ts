import { test, expect } from '@playwright/test';
test('operator edits customer information and menus with real Dine, AdminApi and BFF', async ({
  page,
}) => {
  test.skip(!process.env.DINE_ADMIN_TEST_ID, 'Requires isolated Dine/Admin fixtures.');
  test.setTimeout(120000);
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.goto('/dine/businesses/' + process.env.DINE_ADMIN_TEST_ID);
  await expect(
    page.getByRole('heading', { name: 'Admin test restoranı 1', exact: true }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'İşletme bilgileri', exact: true }).click();
  await page
    .getByLabel('İşlem gerekçesi', { exact: true })
    .fill('Müşteri talebiyle sentetik destek testi');
  await page.getByLabel('İşletme adı', { exact: true }).fill('Destek test işletmesi');
  await page.getByLabel('Telefon', { exact: true }).fill('+905551234567');
  await page
    .getByRole('button', { name: 'Değişiklikleri gözden geçir', exact: true })
    .first()
    .click();
  await page.getByRole('button', { name: 'Değişiklikleri kaydet', exact: true }).click();
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await page.getByRole('button', { name: 'Değişiklikleri kaydet', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Değişiklikleri kaydet', exact: true })
    .click();
  await expect(
    page.getByRole('heading', { name: 'Destek test işletmesi', exact: true }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'Menüler', exact: true }).click();
  await page.getByRole('button', { name: 'Yeni menü', exact: true }).click();
  await page.getByLabel('Menü adı', { exact: true }).fill('Destek menüsü');
  await page.getByRole('button', { name: 'Değişiklikleri gözden geçir', exact: true }).click();
  await page.getByRole('button', { name: 'Menüyü oluştur', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Menüyü oluştur', exact: true })
    .click();
  await page.getByRole('button', { name: 'Destek menüsü', exact: true }).click();
  await page.getByRole('button', { name: 'Kategori ekle', exact: true }).click();
  await page.getByLabel('Kategori adı', { exact: true }).fill('İçecekler');
  await page.getByRole('button', { name: 'Değişiklikleri gözden geçir', exact: true }).click();
  await page.getByRole('button', { name: 'Değişiklikleri kaydet', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Değişiklikleri kaydet', exact: true })
    .click();
  await expect(page.getByRole('cell', { name: 'İçecekler', exact: true })).toBeVisible();
  // Select a category through the accessible Kumo listbox.
  await page.getByRole('combobox', { name: 'Kategori seçin', exact: true }).click();
  await page.getByRole('option', { name: 'İçecekler', exact: true }).click();
  await page.getByRole('button', { name: 'Ürün ekle', exact: true }).click();
  await page.getByLabel('Ürün adı', { exact: true }).fill('Destek kahvesi');
  await page.getByLabel('Fiyat (kuruş; 12500 = 125 TL)', { exact: true }).fill('17500');
  await page.getByRole('button', { name: 'Değişiklikleri gözden geçir', exact: true }).click();
  await page.getByRole('button', { name: 'Değişiklikleri kaydet', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Değişiklikleri kaydet', exact: true })
    .click();
  await expect(page.getByRole('cell', { name: 'Destek kahvesi', exact: true })).toBeVisible();
  await expect(page.getByRole('cell', { name: '175 TRY', exact: true })).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-support-menu-light.png', fullPage: true });
  await page.emulateMedia({ colorScheme: 'dark' });
  await page.screenshot({ path: '/tmp/huzstudio-support-menu-dark.png', fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.screenshot({ path: '/tmp/huzstudio-support-menu-mobile.png', fullPage: true });
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.getByRole('button', { name: 'Yayın', exact: true }).click();
  await page.getByRole('button', { name: 'Taslağı önizle', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Taslak önizlemesi', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Menüyü yayınla', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Menüyü yayınla', exact: true })
    .click();
  await expect(page.getByText(/Menü yayında\. Yayın revizyonu: 1/)).toBeVisible();
  await page.getByRole('button', { name: 'Yedek oluştur', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Yedek oluştur', exact: true })
    .click();
  await page.getByRole('button', { name: 'Yedekler', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Geri yükle', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Önizle', exact: true }).click();
  await expect(page.getByRole('cell', { name: 'İçecekler', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Destek notları', exact: true }).click();
  await page
    .getByLabel('Destek notu', { exact: true })
    .fill('Menü fiyatı müşteri talebiyle güncellendi.');
  await page.getByRole('button', { name: 'Değişiklikleri gözden geçir', exact: true }).click();
  await page.getByRole('button', { name: 'Notu ekle', exact: true }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'Notu ekle', exact: true }).click();
  await expect(
    page.getByRole('cell', { name: 'Menü fiyatı müşteri talebiyle güncellendi.', exact: true }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'Çözüldü işaretle', exact: true }).click();
  await page
    .getByRole('dialog')
    .getByRole('button', { name: 'Çözüldü işaretle', exact: true })
    .click();
  await expect(page.getByRole('cell', { name: 'Çözüldü', exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Domain ve QR', exact: true }).click();
  await expect(page.getByRole('button', { name: 'QR indir (PNG)', exact: true })).toBeVisible();
  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'QR indir (PNG)', exact: true }).click();
  expect((await download).suggestedFilename()).toBe('menu-qr.png');
  await page.getByRole('button', { name: 'Medya', exact: true }).click();
  await expect(page.getByLabel('Görsel dosyası (PNG, JPEG, WebP; en fazla 5 MB)')).toBeVisible();
  await page.getByRole('button', { name: 'Ziyaretler', exact: true }).click();
  await expect(
    page.getByRole('heading', { name: 'Ziyaret istatistikleri', exact: true }),
  ).toBeVisible();
  await expect(
    page.getByText('Son 30 günde 0 farklı anonim ziyaretçi.', { exact: false }),
  ).toBeVisible();
  await page.getByRole('button', { name: 'İşlem geçmişi', exact: true }).click();
  await expect(page.getByRole('cell', { name: 'Tamamlandı', exact: true }).first()).toBeVisible();
  await page.screenshot({ path: '/tmp/huzstudio-support-history-dark.png', fullPage: true });
});
