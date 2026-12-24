import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './tests/e2e',
  preserveOutput: 'never',
  fullyParallel: false,
  workers: 1,
  timeout: 60000,
  use: {
    baseURL: 'http://127.0.0.1:3101',
    headless: true,
    trace: 'off',
    screenshot: 'off',
    video: 'off',
  },
  webServer: {
    command: 'npm run start -- --hostname 127.0.0.1 --port 3101',
    url: 'http://127.0.0.1:3101/signin',
    reuseExistingServer: false,
    env: {
      AUTH_APP_ORIGIN: 'http://127.0.0.1:3101',
      AUTH_BACKEND_ORIGIN: process.env.AUTH_E2E_BACKEND ?? 'http://127.0.0.1:5081',
      AUTH_LOCAL_BACKEND: 'true',
      AUTH_ACCOUNT_ORIGIN: 'http://127.0.0.1:3202',
      AUTH_ACCOUNT_CLIENT_ID: 'huzstudio-account',
      AUTH_SSO_COOKIE_PASSWORD: 'Synthetic-authorization-cookie-password-for-tests-only',
    },
  },
});
