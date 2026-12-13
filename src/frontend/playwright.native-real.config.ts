import { defineConfig } from '@playwright/test';
import base from './playwright.config';
export default defineConfig(base, {
  testMatch: 'native-real.spec.ts', timeout: 120000,
  projects: [
    { name: 'Native real desktop', use: { viewport: { width: 1440, height: 1000 } } },
    { name: 'Native real mobile', use: { viewport: { width: 390, height: 844 } } },
  ],
  use: { baseURL: process.env.RECONEXAO_NATIVE_URL ?? 'https://localhost:5183' },
});
