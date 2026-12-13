import { defineConfig } from '@playwright/test';
import base from './playwright.config';
export default defineConfig(base, {
  testMatch: 'native-forms.spec.ts',
  use: { baseURL: process.env.RECONEXAO_NATIVE_URL ?? 'https://localhost:5183' },
  projects: [
    { name: 'Native Chrome 360', use: { viewport: { width: 360, height: 800 } } },
    { name: 'Native Chrome 1440', use: { viewport: { width: 1440, height: 1000 } } },
  ],
});
