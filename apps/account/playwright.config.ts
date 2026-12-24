import { defineConfig } from '@playwright/test';
export default defineConfig({
  testDir: './tests/e2e',
  workers: 1,
  preserveOutput: 'never',
  use: { baseURL: 'http://127.0.0.1:3202', trace: 'off', screenshot: 'off', video: 'off' },
  webServer: {
    command: 'npm run start -- --hostname 127.0.0.1 --port 3202',
    url: 'http://127.0.0.1:3202/auth/callback',
    reuseExistingServer: !!process.env.ACCOUNT_E2E_REUSE_SERVER,
    env: {
      ACCOUNT_APP_ORIGIN: 'http://127.0.0.1:3202',
      ACCOUNT_AUTH_ORIGIN: 'http://127.0.0.1:3101',
      ACCOUNT_ISSUER: 'http://127.0.0.1:5081/',
      ACCOUNT_LOCATION_ORIGIN: 'http://127.0.0.1:5083',
      ACCOUNT_LOCAL_DEVELOPMENT: 'true',
      ACCOUNT_SESSION_PASSWORD: 'Synthetic-account-cookie-password-for-tests-only',
    },
  },
});
