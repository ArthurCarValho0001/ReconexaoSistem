import { defineConfig } from '@playwright/test';
import base from './playwright.config';

export default defineConfig(base, {
  testMatch: 'learning.spec.ts',
  projects: [
    { name: 'Chrome 360', use: { viewport: { width: 360, height: 800 } } },
    { name: 'Chrome 768', use: { viewport: { width: 768, height: 1024 } } },
    { name: 'Chrome 1440', use: { viewport: { width: 1440, height: 900 } } },
  ],
});
