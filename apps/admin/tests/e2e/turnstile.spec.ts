import { test, expect } from '@playwright/test';

test('Failed challenge script keeps forms closed and permits an explicit retry', async ({
  page,
}) => {
  await page.route('**/api/admin-auth/v1/challenge', (route) =>
    route.fulfill({ json: { enabled: true, siteKey: 'synthetic-site-key' } }),
  );
  await page.route(
    'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit',
    (route) => route.abort(),
  );
  await page.goto('/login');
  await expect(
    page.getByText(
      'Güvenlik doğrulaması tamamlanamadı. Bağlantınızı kontrol edip tekrar deneyin.',
      { exact: true },
    ),
  ).toBeVisible();
  await expect(page.getByRole('button', { name: 'Giriş yap', exact: true })).toBeDisabled();
  await page.getByRole('button', { name: 'Doğrulamayı yenile', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Giriş yap', exact: true })).toBeDisabled();
});

test('Reusable widget forwards proof, refreshes after rejection, and removes widgets on navigation', async ({
  page,
}) => {
  test.skip(!process.env.ADMIN_ROOT_EMAIL, 'Use isolated backend integration.');
  await page.route('**/api/admin-auth/v1/challenge', (route) =>
    route.fulfill({ json: { enabled: true, siteKey: 'synthetic-site-key' } }),
  );
  await page.route(
    'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit',
    (route) =>
      route.fulfill({
        contentType: 'application/javascript',
        body: `
    window.widgetRenders=0; window.widgetRemovals=0;
    window.turnstile={render(container,options){
      const id=String(++window.widgetRenders);
      const marker=document.createElement('p'); marker.textContent='Sentetik test doğrulaması'; container.appendChild(marker);
      queueMicrotask(()=>options.callback('synthetic-proof-'+id)); return id;
    },remove(){window.widgetRemovals++;document.querySelectorAll('p').forEach(p=>{if(p.textContent==='Sentetik test doğrulaması')p.remove()})}};
  `,
      }),
  );
  await page.goto('/login');
  await page.getByLabel('E-posta adresi').fill(process.env.ADMIN_ROOT_EMAIL!);
  await page.getByLabel('Parola', { exact: true }).fill('Synthetic-wrong!long-password');
  const failed = page.waitForRequest(
    (request) => request.url().endsWith('/admin-auth/v1/sessions') && request.method() === 'POST',
  );
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  expect((await failed).headers()['x-turnstile-token']).toBe('synthetic-proof-1');
  await expect(
    page.getByText('Giriş bilgileri veya doğrulama kodu geçersiz.', { exact: true }),
  ).toBeVisible();
  await expect
    .poll(() => page.evaluate(() => (window as unknown as { widgetRenders: number }).widgetRenders))
    .toBe(2);
  await page.getByLabel('Parola', { exact: true }).fill(process.env.ADMIN_ROOT_PASSWORD!);
  await page.getByRole('button', { name: 'Giriş yap', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Genel bakış', exact: true })).toBeVisible();
  expect(
    await page.evaluate(() => (window as unknown as { widgetRemovals: number }).widgetRemovals),
  ).toBeGreaterThan(0);
});
