import { test, expect } from '@playwright/test';
for (const [country, browser, locale, title] of [
  ['TR', 'en-US', 'tr', 'Şifrenizi mi unuttunuz?'],
  ['US', 'tr-TR', 'en', 'Forgot your password?'],
  ['XX', 'tr-TR', 'tr', 'Şifrenizi mi unuttunuz?'],
  ['', 'de-DE', 'en', 'Forgot your password?'],
]) {
  test.describe(`country ${country || 'missing'}, browser ${browser}`, () => {
    test.use({ locale: browser });
    test('anonymous language uses country then browser', async ({ page }) => {
      if (country) await page.setExtraHTTPHeaders({ 'CF-IPCountry': country });
      await page.goto('/forgot-password');
      await expect(page.locator('html')).toHaveAttribute('lang', locale);
      await expect(page.getByRole('heading', { name: title, exact: true })).toBeVisible();
    });
  });
}
