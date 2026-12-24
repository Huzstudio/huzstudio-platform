import { test, expect } from '@playwright/test';

for (const required of [true, false]) {
  test(
    required
      ? 'Sign In automatically continues to MFA and retains credentials only for the next step'
      : 'Invalid credentials stay on Sign In without exposing MFA status',
    async ({ page }) => {
      await page.route('**/api/auth/v1/challenge', (route) =>
        route.fulfill({ json: { enabled: false, siteKey: null } }),
      );
      await page.route('**/api/auth/v1/csrf', (route) =>
        route.fulfill({ json: { token: 'synthetic-csrf' } }),
      );
      const requests: Record<string, string>[] = [];
      await page.route('**/api/auth/v1/sessions', async (route) => {
        requests.push(route.request().postDataJSON());
        await route.fulfill({
          status: required && requests.length === 1 ? 409 : 401,
          json:
            required && requests.length === 1 ? { code: 'two_factor_required' } : { status: 401 },
        });
      });
      await page.goto('/signin');
      await expect(page.getByRole('button', { name: 'Use two-factor authentication' })).toHaveCount(
        0,
      );
      await page.getByLabel('Email', { exact: true }).fill('synthetic@example.invalid');
      await page.getByLabel('Password', { exact: true }).fill('Synthetic-password-long!');
      await page.getByRole('button', { name: 'Sign In', exact: true }).click();
      if (required) {
        await expect(page).toHaveURL('/two-factor');
        await page.getByLabel('Authentication Code', { exact: true }).fill('123456');
        await page.getByRole('button', { name: 'Verify and Sign In', exact: true }).click();
        await expect.poll(() => requests.length).toBe(2);
        expect(requests[1]).toEqual({
          email: 'synthetic@example.invalid',
          password: 'Synthetic-password-long!',
          twoFactorCode: '123456',
        });
      } else {
        await expect(page.locator('form [role=alert]')).toContainText('invalid');
        await expect(page).toHaveURL('/signin');
      }
      expect(
        await page.evaluate(() => ({ local: localStorage.length, session: sessionStorage.length })),
      ).toEqual({ local: 0, session: 0 });
    },
  );
}
