import { test, expect, type Page } from '@playwright/test';

// A API real limita /api/auth/login a 20 tentativas por minuto; a regressão completa pode atingir o limite.
// Em vez de afrouxar o limitador, aguarda a janela seguinte e tenta novamente.
export async function submitLogin(page: Page, email: string, password: string) {
  for (let attempt = 0; ; attempt++) {
    await page.getByLabel('E-mail', { exact: true }).fill(email);
    await page.getByLabel('Senha', { exact: true }).fill(password);
    await page.getByRole('button', { name: 'Entrar', exact: true }).click();
    const account = page.getByRole('heading', { name: 'Sua conta', exact: true });
    const limited = page.getByRole('alert').filter({ hasText: 'Muitas tentativas' });
    await expect(account.or(limited)).toBeVisible();
    if (await account.isVisible() || attempt >= 2) break;
    test.info().setTimeout(test.info().timeout + 70_000);
    await page.waitForTimeout(61_000);
  }
  await expect(page.getByRole('heading', { name: 'Sua conta', exact: true })).toBeVisible();
}
