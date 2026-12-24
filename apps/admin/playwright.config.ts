import { defineConfig } from '@playwright/test';
import { stagingOrigin } from './tests/support/staging-origin';
const port = process.env.ADMIN_TEST_PORT ?? '3100';
const externalOrigin = stagingOrigin(process.env.ADMIN_STAGING_ORIGIN);
export default defineConfig({
  testDir: './tests/e2e',
  fullyParallel: false,
  workers: 1,
  timeout: 45000,
  use: {
    baseURL: externalOrigin ?? `http://localhost:${port}`,
    trace: 'off',
    screenshot: 'off',
    video: 'off',
  },
  webServer: externalOrigin
    ? undefined
    : {
        command: 'npm run start',
        url: `http://localhost:${port}/login`,
        reuseExistingServer: false,
        timeout: 60000,
        env: {
          PORT: port,
          HOSTNAME: '127.0.0.1',
          ADMIN_APP_ORIGIN: `http://localhost:${port}`,
          ADMIN_BACKEND_ORIGIN: process.env.ADMIN_BASE_URL ?? 'http://127.0.0.1:5082',
          ADMIN_LOCAL_BACKEND: 'true',
        },
      },
});
