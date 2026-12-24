import { test, expect } from '@playwright/test';
import { readFile, readdir } from 'node:fs/promises';
import { join } from 'node:path';

test('Anonymous routes, BFF origin and cookie boundaries fail closed', async ({
  page,
  request,
}) => {
  await page.goto('/users');
  if (process.env.ADMIN_BASE_URL) await expect(page).toHaveURL(/\/login$/);
  else
    await expect(
      page.getByRole('heading', { name: 'Yönetim servisine ulaşılamıyor' }),
    ).toBeVisible();
  const arbitrary = await request.get('/api/internal/admin/v1/users');
  expect(arbitrary.status()).toBe(404);
  const hostile = await request.post('/api/admin-auth/v1/sessions', {
    headers: { origin: 'https://hostile.invalid' },
    data: { email: 'unknown@example.invalid', password: 'not-a-real-password' },
  });
  expect(hostile.status()).toBe(403);
  const response = await request.get('/login');
  expect(response.headers()['content-security-policy']).toContain("'nonce-");
  expect(response.headers()['content-security-policy'].split('; style-src')[0]).not.toContain(
    'unsafe-inline',
  );
});

test('Real admin API powers overview, directory, roles, invitation and limited access', async ({
  page,
  browser,
}) => {
  test.skip(!process.env.ADMIN_ROOT_EMAIL, 'Use the isolated backend integration post-check.');
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.name));
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await page.setViewportSize({ width: 1440, height: 1000 });
  await expect(page.getByRole('complementary', { name: 'Yönetim gezinmesi' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Hesap menüsü' })).toBeVisible();
  await page.getByRole('button', { name: 'Hesap menüsü' }).click();
  await page.getByRole('menuitem', { name: 'Görünüm', exact: true }).click();
  await page.getByRole('menuitemradio', { name: 'Koyu', exact: true }).click();
  await expect(page.getByRole('menuitemradio', { name: 'Koyu', exact: true })).toBeHidden();
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'dark');
  await page.screenshot({ path: '/tmp/huzstudio-admin-dark.png', fullPage: true });
  await page.getByRole('button', { name: 'Hesap menüsü' }).click();
  await page.getByRole('menuitem', { name: 'Görünüm', exact: true }).click();
  await page.getByRole('menuitemradio', { name: 'Açık', exact: true }).click();
  await expect(page.getByRole('menuitemradio', { name: 'Açık', exact: true })).toBeHidden();
  await expect(page.locator('html')).toHaveAttribute('data-mode', 'light');

  await page.screenshot({ path: '/tmp/huzstudio-admin-desktop.png', fullPage: true });
  await page.getByLabel('Menüde ara').fill('Roller');
  await expect(
    page
      .getByRole('navigation', { name: 'Ana gezinme', exact: true })
      .getByRole('link', { name: 'Roller ve izinler' }),
  ).toBeVisible();
  await expect(
    page
      .getByRole('navigation', { name: 'Ana gezinme', exact: true })
      .getByRole('link', { name: 'Genel kullanıcılar' }),
  ).toHaveCount(0);
  await page.getByLabel('Menüde ara').fill('');
  await page
    .getByRole('navigation', { name: 'Ana gezinme', exact: true })
    .getByRole('link', { name: 'Genel kullanıcılar' })
    .click();
  await expect(page.getByRole('columnheader', { name: 'Kullanıcı', exact: true })).toBeVisible();
  await expect(page.getByRole('cell', { name: 'Doğrulandı', exact: true }).first()).toBeVisible();
  await page
    .getByRole('navigation', { name: 'Ana gezinme', exact: true })
    .getByRole('link', { name: 'Roller ve izinler' })
    .click();
  await page.getByRole('link', { name: 'Rol oluştur', exact: true }).click();
  const roleName = 'Browser' + Date.now();
  await page.getByLabel('Rol adı').fill(roleName);
  await page.getByLabel('Açıklama').fill('Synthetic browser verification');
  await page.getByRole('checkbox', { name: 'administration.overview.read', exact: false }).check();
  await page
    .getByRole('checkbox', { name: 'administration.administrators.read', exact: false })
    .check();
  await page.getByRole('button', { name: 'Rolü kaydet' }).click();
  await expect(page.getByRole('link', { name: roleName, exact: true })).toBeVisible();
  await page.getByRole('link', { name: roleName, exact: true }).click();
  await page.getByRole('button', { name: 'Rolü sil', exact: true }).click();
  const confirmation = page.getByRole('dialog');
  await expect(confirmation.getByRole('heading', { name: 'Özel rolü sil' })).toBeVisible();
  await confirmation.getByRole('button', { name: 'Vazgeç' }).click();
  await expect(confirmation).toBeHidden();

  await page
    .getByRole('navigation', { name: 'Ana gezinme', exact: true })
    .getByRole('link', { name: 'Yöneticiler', exact: true })
    .click();
  await page.getByRole('link', { name: 'Yönetici davet et' }).click();
  const email = 'browser' + Date.now() + '@example.invalid';
  const password = 'Browser-test9!long-password';
  await page.getByLabel('Ad', { exact: true }).fill('Browser');
  await page.getByLabel('Soyad', { exact: true }).fill('Tester');
  await page.getByLabel('E-posta adresi').fill(email);
  await page.getByRole('checkbox', { name: roleName, exact: false }).check();
  await page.getByRole('button', { name: 'Davet gönder' }).click();
  await expect(page.getByRole('status')).toContainText('Davet oluşturuldu');
  let invitation: { userId: string; token: string } | undefined;
  const mailbox = join(process.env.ADMIN_LOCAL_DELIVERY_ROOT!, 'mailbox');
  await expect
    .poll(async () => {
      for (const file of await readdir(mailbox)) {
        const message = JSON.parse(await readFile(join(mailbox, file), 'utf8'));
        if (message.Email === email && message.Purpose === 'invitation') {
          invitation = { userId: message.UserId, token: message.Token };
          return true;
        }
      }
      return false;
    })
    .toBe(true);
  const context = await browser.newContext({ baseURL: new URL(page.url()).origin });
  const limited = await context.newPage();
  await limited.goto('/activate');
  await limited.getByLabel('Hesap kimliği').fill(invitation!.userId);
  await limited.getByLabel('Doğrulama kodu').fill(invitation!.token);
  await limited.getByLabel('Yeni parola').fill(password);
  await limited.getByRole('button', { name: 'Daveti kabul et' }).click();
  await expect(limited.getByRole('status')).toContainText('Parolanız kaydedildi');
  await limited.goto('/login');
  await limited.getByLabel('E-posta adresi').fill(email);
  await limited.getByLabel('Parola', { exact: true }).fill(password);
  await limited.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(limited.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  await expect(
    limited
      .getByRole('navigation', { name: 'Ana gezinme', exact: true })
      .getByRole('link', { name: 'Genel kullanıcılar' }),
  ).toHaveCount(0);
  await limited.goto('/administrators/' + invitation!.userId);
  await expect(limited.getByRole('heading', { name: 'Browser Tester', exact: true })).toBeVisible();
  await expect(
    limited.getByText('Rol listesini görüntüleme izniniz bulunmuyor.', { exact: true }),
  ).toBeVisible();
  expect((await context.request.get('/api/admin/v1/roles')).status()).toBe(403);
  await limited.goto('/users');
  await expect(
    limited.getByRole('heading', { name: 'Bu alana erişim yetkiniz yok' }),
  ).toBeVisible();
  const forbidden = await context.request.get('/api/admin/v1/users');
  expect(forbidden.status()).toBe(403);
  for (const route of ['/organizations', '/products', '/operations']) {
    await limited.goto(route);
    await expect(
      limited.getByRole('heading', { name: 'Bu alana erişim yetkiniz yok' }),
    ).toBeVisible();
  }
  for (const route of [
    'organizations',
    'products',
    'operations/logs?service=huzstudio-platform-api',
  ]) {
    const response = await context.request.get('/api/admin/v1/' + route);
    expect(response.status()).toBe(403);
  }
  await context.close();
  await page.goto('/audit');
  await expect(page.getByText('role_created', { exact: true }).first()).toBeVisible();
  await page
    .getByRole('button', { name: 'Yalnız role_created işlemlerini göster' })
    .first()
    .click();
  await expect(page).toHaveURL(/\/audit\?event=role_created$/);
  await expect(page.getByLabel('İşlem kodu')).toHaveValue('role_created');
  await expect(page.locator('table a[href^="/roles/"]').first()).toBeVisible();
  await page.getByRole('button', { name: 'Bu hedefin kayıtlarını göster' }).first().click();
  await expect(page).toHaveURL(/event=role_created&targetType=role&targetId=[0-9a-f-]+$/);
  await expect(page.getByText('role_created', { exact: true })).toHaveCount(1);
  await page.getByRole('button', { name: 'Temizle' }).click();
  await expect(page).toHaveURL(/\/audit$/);
  await page.goto('/');
  await page.setViewportSize({ width: 390, height: 844 });
  await expect(page.getByRole('button', { name: 'Hesap menüsü' })).toBeInViewport();
  await expect(page.getByRole('button', { name: 'Gezinme menüsünü aç' })).toBeInViewport();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(390);
  await page.getByRole('button', { name: 'Menüyü aç' }).click();
  await expect(page.getByRole('navigation', { name: 'Ana gezinme', exact: true })).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('navigation', { name: 'Ana gezinme', exact: true })).toBeHidden();
  await expect(page.getByRole('button', { name: 'Menüyü aç' })).toBeFocused();
  await page.getByRole('button', { name: 'Menüyü aç' }).click();
  await page.screenshot({ path: '/tmp/huzstudio-admin-mobile.png', fullPage: true });
  expect(errors).toEqual([]);
});
