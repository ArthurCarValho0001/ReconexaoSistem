import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: './e2e',
  testMatch: process.env.RECONEXAO_API_OFFLINE === '1' ? 'offline.spec.ts' : /(?:foundation|auth|reports|google|entry|learning|threefm)\.spec\.ts/,
  workers: 1,
  reporter: 'list',
  use: {
    baseURL: process.env.RECONEXAO_UI_URL ?? 'https://localhost:5173',
    channel: 'chrome',
    ignoreHTTPSErrors: true,
    screenshot: 'only-on-failure',
  },
});
