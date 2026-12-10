import { test, expect, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const password: string = JSON.parse(readFileSync(fileURLToPath(new URL('../../../local-data/auth-test.json', import.meta.url)), 'utf8')).password;

async function login(page: Page, email: string, suffix = '') {
  await page.goto('/' + suffix);
  await page.getByLabel('E-mail', { exact: true }).fill(email);
  await page.getByLabel('Senha', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Entrar', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Sua conta', exact: true })).toBeVisible();
}

test('retorno forjado não vincula conta nem expõe área administrativa ao aluno', async ({ page }) => {
  await login(page, 'aluno.a@example.test', '?googleAttempt=11111111-1111-1111-1111-111111111111');
  await expect(page.getByRole('heading', { name: 'Sua conta Google', exact: true })).toBeVisible();
  await expect(page.getByText('Integração Google não habilitada neste ambiente.')).toBeVisible();
  await expect(page.getByText('Nenhuma conta Google vinculada.', { exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Confirmar conta Google' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Autorizar conta proprietária' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Vincular conta Google' })).toBeDisabled();
  await expect.poll(() => new URL(page.url()).searchParams.has('googleAttempt')).toBe(false);
  expect((await page.request.get('/api/admin/google/forms/catalog')).status()).toBe(403);
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Sua conta Google', exact: true })).toHaveCount(0);
});

test('admin exige conferência explícita do formulário e aviso de revogação sem enviar Google', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await login(page, 'admin@example.test');
  await page.getByRole('button', { name: 'Google Forms', exact: true }).click();
  await expect(page.getByRole('heading', { level: 3, name: 'Google Forms — prova local', exact: true })).toBeVisible();
  await expect(page.getByText('Integração Google não habilitada neste ambiente.')).toBeVisible();
  const checks = page.locator('.google-panel input[type=checkbox]');
  await expect(checks).toHaveCount(2);
  await expect(checks.nth(0)).not.toBeChecked();
  await expect(checks.nth(1)).not.toBeChecked();
  await expect(page.getByRole('button', { name: 'Cadastrar formulário de prova', exact: true })).toBeDisabled();
  await expect(page.getByRole('button', { name: 'Revogar autorização proprietária', exact: true })).toBeDisabled();
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Entrar', exact: true })).toBeVisible();
  expect((await page.request.get('/api/admin/google/forms/status')).status()).toBe(401);
});

async function simulatedCandidate(page: Page, expiresAt: string) {
  const id = '22222222-2222-2222-2222-222222222222';
  await page.route('**/api/admin/google/forms/status', route => route.fulfill({ json: { status: 'not_authorized', authorizedAt: null } }));
  await page.route('**/api/admin/google/forms/catalog', route => route.fulfill({ json: { items: [] } }));
  await page.route('**/api/google/attempts/' + id, route => route.fulfill({ json: {
    id, purpose: 'owner', status: 'candidate', email: 'proprietaria-ficticia@example.test', expiresAt,
  } }));
  await login(page, 'admin@example.test', '?googleAttempt=' + id);
  await expect(page.getByRole('button', { name: 'Confirmar conta Google', exact: true })).toBeVisible();
  return id;
}

test('simulação: conflito de tentativa vencida explica recuperação e remove confirmação', async ({ page }) => {
  const id = await simulatedCandidate(page, new Date(Date.now() + 60000).toISOString());
  await page.route('**/api/google/attempts/' + id + '/confirm', route => route.fulfill({ status: 409, json: { status: 'attempt_unavailable' } }));
  await page.getByRole('button', { name: 'Confirmar conta Google', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('Esta tentativa expirou ou já foi usada. Inicie uma nova autorização Google');
  await expect(page.getByRole('button', { name: 'Confirmar conta Google', exact: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Autorizar conta proprietária', exact: true })).toBeEnabled();
  await expect(page.getByText('Autorização da proprietária: Não autorizada.')).toBeVisible();
});

test('simulação: prazo vencido na tela remove confirmação sem conceder vínculo', async ({ page }) => {
  const now = Date.now();
  await page.clock.install({ time: new Date(now) });
  await simulatedCandidate(page, new Date(now + 60000).toISOString());
  await page.clock.runFor(61000);
  await expect(page.getByText('Esta tentativa expirou. Inicie uma nova autorização Google e confirme a conta assim que retornar.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Confirmar conta Google', exact: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Autorizar conta proprietária', exact: true })).toBeEnabled();
});
