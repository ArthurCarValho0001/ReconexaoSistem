import type { Page } from '@playwright/test';
import path from 'node:path';

export async function openFixture(page: Page, fragment = '') {
  if (process.env.RECONEXAO_UI_DIST === '1') {
    const origin = 'https://reconexao.example.test';
    await page.route(origin + '/favicon.svg', route => route.fulfill({ path: path.resolve('dist/favicon.svg') }));
    await page.route(origin + '/', route => route.fulfill({ path: path.resolve('dist/index.html') }));
    await page.route(origin + '/assets/*', route => {
      const name = path.posix.basename(new URL(route.request().url()).pathname);
      return /^[\w-]+\.(js|css|svg)$/.test(name)
        ? route.fulfill({ path: path.resolve('dist/assets', name) }) : route.abort();
    });
    await page.goto(origin + '/' + fragment);
  } else await page.goto('/' + fragment);
}
