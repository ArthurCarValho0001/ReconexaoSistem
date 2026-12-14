import { test, expect, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { randomUUID } from 'node:crypto';
import { submitLogin } from './realLogin';
const password: string = JSON.parse(readFileSync(new URL('../../../local-data/auth-test.json', import.meta.url), 'utf8')).password;
async function login(page: Page, email: string) { await page.goto('/'); await submitLogin(page, email, password); }
async function post(page: Page, url: string, data: unknown) {
  const csrf = await page.request.get('/api/auth/csrf');
  const { token } = await csrf.json();
  return page.request.post(url, { data, headers: { 'X-CSRF-TOKEN': token } });
}
async function published(page: Page, body: unknown) {
  const created = await post(page, '/api/admin/native-forms', body);
  expect(created.status()).toBe(201);
  const draft = await created.json();
  const result = await post(page, `/api/admin/native-forms/${draft.id}/publish`, { revision: draft.revision });
  expect(result.status()).toBe(200);
  return result.json();
}
const options = [{ id: 'a', label: 'Alternativa A', value: 0 }, { id: 'b', label: 'Alternativa B', value: 4 }];
const q = (id: string, type: string, extra = {}) => ({ id, title: 'Pergunta ' + id, type, required: true, options: type === 'single' || type === 'multiple' ? options : [], weight: 1, reverse: false, ...extra });


test.beforeAll(async ({ browser }) => {
  const context = await browser.newContext({ baseURL: process.env.RECONEXAO_NATIVE_URL ?? 'https://localhost:5183', ignoreHTTPSErrors: true });
  const page = await context.newPage();
  await login(page, 'admin@example.test');
  const items = (await (await page.request.get('/api/admin/native-forms')).json()).items;
  const initial = items.find((x: { kind: string; status: string }) => x.kind === 'initial' && x.status === 'published') ?? await published(page, {
    activityId: 'FICTICIO_NATIVE_INITIAL_E2E', kind: 'initial', content: { title: 'Inicial nativo sintético E2E', description: 'Exclusivo banco temporário Test.', synthetic: true, questions: [q('inicial', 'short')], dimensions: [], feedbacks: [] },
  });
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
  await login(page, 'aluno.a@example.test');
  expect((await post(page, '/api/student/native-forms/' + initial.id + '/submit', { revision: 0, answers: { inicial: ['FICTICIO_E2E'] } })).status()).toBe(200);
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
  await context.close();
});

test('Home conclui inicial nativo e libera o gate no servidor', async ({ page }, info) => {
  await login(page, 'aluno.b@example.test');
  const entry = await (await page.request.get('/api/student/entry')).json();
  if (!entry.initialCompleted) {
    expect((await page.request.get('/api/pontos/meus')).status()).toBe(403);
    await page.getByRole('button', { name: 'Responder inicial no Reconexão' }).click();
    await page.getByRole('group', { name: '1. Pergunta inicial *', exact: true }).getByRole('textbox').fill('FICTICIO_HOME_NATIVE');
    await expect(page.getByRole('button', { name: 'Revisar envio definitivo' })).toBeEnabled();
    await page.getByRole('button', { name: 'Revisar envio definitivo' }).click();
    await page.getByRole('button', { name: 'Confirmar envio definitivo', exact: true }).click();
    await expect(page.getByRole('status').filter({ hasText: 'Formulário concluído' })).toBeVisible();
  }
  const balance = await page.request.get('/api/pontos/meus'); expect(balance.status()).toBe(200);
  expect((await balance.json()).balance).toBe(10);
  expect((await (await page.request.get('/api/student/entry')).json()).initialCompleted).toBeTruthy();
  await page.screenshot({ path: info.outputPath('native-initial-home.png'), fullPage: true });
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
});

// API/PG reais, conteúdo explicitamente sintético exclusivo do Test. Sem interceptação HTTP.
test('editor, autosave, retomada, seis tipos, conclusão e consulta administrativa reais', async ({ page }, info) => {
  const errors: string[] = []; page.on('pageerror', e => errors.push(e.message));
  await login(page, 'admin@example.test');
  await page.getByRole('button', { name: 'Formulários', exact: true }).click();
  await page.getByRole('button', { name: 'Criar formulário', exact: true }).click();
  await page.getByLabel('Identificador da atividade', { exact: true }).fill('e2e-ui-' + randomUUID());
  await page.getByLabel('Título', { exact: true }).fill('Rascunho sintético E2E');
  await page.getByLabel('Instrumento sintético para testes, sem conteúdo oficial').check();
  await page.getByRole('button', { name: 'Adicionar pergunta', exact: true }).click();
  await page.getByLabel('Enunciado', { exact: true }).fill('Pergunta de demonstração sintética');
  await page.getByRole('button', { name: 'Salvar rascunho', exact: true }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Rascunho salvo.' })).toBeVisible();
  await page.screenshot({ path: info.outputPath('admin-editor.png'), fullPage: true });
  const grant = await post(page, '/api/admin/learning/access/manual', { requestId: randomUUID(), email: 'aluno.a@example.test', reason: 'Concessão exclusivamente fictícia Test E2E nativo' });
  expect(grant.ok()).toBeTruthy();
  const title = 'Seis tipos sintéticos ' + randomUUID().slice(0, 8);
  const moduleResponse = await post(page, '/api/admin/catalog/modules', { level: 1, title, description: 'Módulo fictício Test', position: 0, published: true });
  expect(moduleResponse.status()).toBe(200);
  const moduleId = (await moduleResponse.json()).id;
  const form = await published(page, { activityId: 'e2e-common-' + randomUUID(), kind: 'common', moduleId, content: { title, description: 'Somente Test. Não é instrumento oficial.', synthetic: true, questions: [q('curto', 'short'), q('longo', 'long'), q('unica', 'single'), q('multipla', 'multiple'), q('sim', 'boolean'), q('escala', 'scale', { min: -2.5, max: 2.5 })], dimensions: [], feedbacks: [] } });
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
  await login(page, 'aluno.a@example.test');
  const balanceBefore = (await (await page.request.get('/api/pontos/meus')).json()).balance;
  await page.getByRole('button', { name: 'Conteúdos', exact: true }).click();
  const card = page.getByRole('article').filter({ has: page.getByRole('heading', { name: title, exact: true }) });
  await card.getByRole('button', { name: 'Responder exercício no Reconexão', exact: true }).click();
  await page.getByRole('group', { name: '1. Pergunta curto *', exact: true }).getByRole('textbox').fill('=FICTICIO()');
  await expect(page.getByRole('status').filter({ hasText: 'Rascunho salvo.' })).toBeVisible();
  await page.reload();
  await page.getByRole('button', { name: 'Formulários', exact: true }).click();
  await page.getByRole('article').filter({ has: page.getByRole('heading', { name: title, exact: true }) }).getByRole('button', { name: 'Responder formulário', exact: true }).click();
  await expect(page.getByRole('group', { name: '1. Pergunta curto *', exact: true }).getByRole('textbox')).toHaveValue('=FICTICIO()');
  await page.getByRole('group', { name: '2. Pergunta longo *', exact: true }).getByRole('textbox').fill('<script>texto literal fictício</script>');
  await page.getByRole('group', { name: '3. Pergunta unica *', exact: true }).getByLabel('Alternativa B').check();
  await page.getByRole('group', { name: '4. Pergunta multipla *', exact: true }).getByLabel('Alternativa A').check();
  await page.getByRole('group', { name: '4. Pergunta multipla *', exact: true }).getByLabel('Alternativa B').check();
  await page.getByRole('group', { name: '5. Pergunta sim *', exact: true }).getByLabel('Sim', { exact: true }).check();
  await page.getByRole('group', { name: '6. Pergunta escala *', exact: true }).getByRole('spinbutton').fill('1.5');
  await expect(page.getByRole('button', { name: 'Revisar envio definitivo' })).toBeEnabled();
  await page.getByRole('button', { name: 'Revisar envio definitivo' }).click();
  await page.getByRole('button', { name: 'Confirmar envio definitivo', exact: true }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Formulário concluído' })).toBeVisible();
  await expect(page.getByText('Conclusão registrada: +10 pontos de progressão.', { exact: true })).toBeVisible();
  const balanceAfter = (await (await page.request.get('/api/pontos/meus')).json()).balance;
  expect(balanceAfter - balanceBefore).toBe(10);
  const replay = await post(page, `/api/student/native-forms/${form.id}/submit`, { revision: 0, answers: {} });
  expect(replay.status()).toBe(200);
  expect((await (await page.request.get('/api/pontos/meus')).json()).balance).toBe(balanceAfter);
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth);
  expect(overflow).toBeFalsy();
  await page.screenshot({ path: info.outputPath('student-completed.png'), fullPage: true });
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
  await login(page, 'admin@example.test');
  const responses = await page.request.get(`/api/admin/native-forms/${form.id}/responses`);
  expect((await responses.json()).items).toHaveLength(1);
  const csv = await page.request.get(`/api/admin/native-forms/${form.id}/export`);
  expect(csv.status()).toBe(200);
  expect(await csv.text()).toContain("'=FICTICIO()");
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
  expect(errors).toEqual([]);
});

test('3FM sintético real gera relatório próprio com radar e histórico protegido', async ({ page }, info) => {
  await login(page, 'admin@example.test');
  const title = '3FM sintético E2E ' + randomUUID().slice(0, 8);
  const dimensions = Array.from({ length: 5 }, (_, i) => ({ key: 'd' + i, name: 'Dimensão sintética ' + (i + 1) }));
  const pillars = ['fe', 'forma', 'forca', 'mudanca'];
  const form = await published(page, { activityId: 'e2e-threefm-' + randomUUID(), kind: 'threefm', content: { title, description: 'Fictício, exclusivo Test; sem homologação metodológica.', synthetic: true, dimensions, feedbacks: [], questions: Array.from({ length: 40 }, (_, i) => q('q' + i, 'single', { dimension: 'd' + (i % 5), pillar: pillars[i % 4] })) } });
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
  await login(page, 'aluno.a@example.test');
  await page.getByRole('button', { name: 'Formulários', exact: true }).click();
  await page.getByRole('article').filter({ has: page.getByRole('heading', { name: title, exact: true }) }).getByRole('button', { name: 'Responder formulário', exact: true }).click();
  for (let step = 0; step < 8; step++) {
    await expect(page.getByText(`Etapa ${step + 1} de 8`, { exact: true })).toBeVisible();
    await expect(page.getByRole('group', { name: `1. Pergunta q${step * 5} *`, exact: true })).toBeVisible();
    for (const group of await page.locator('.native-fields fieldset').all()) await group.getByLabel('Alternativa B').check();
    if (step < 7) await page.getByRole('button', { name: 'Próxima etapa' }).click();
  }
  await expect(page.getByRole('progressbar')).toHaveAttribute('value', '40');
  await expect(page.getByRole('button', { name: 'Revisar envio definitivo' })).toBeEnabled();
  await page.getByRole('button', { name: 'Revisar envio definitivo' }).click();
  await page.getByRole('button', { name: 'Confirmar envio definitivo', exact: true }).click();
  await expect(page.getByRole('status').filter({ hasText: 'Formulário concluído' })).toBeVisible();
  await expect(page.getByRole('img', { name: /Mapa dos pilares/ })).toBeVisible();
  await expect(page.getByText('Resultado geral: 100,00% · Plenitude', { exact: true })).toBeVisible();
  await expect(page.getByRole('meter')).toHaveCount(9);
  await page.screenshot({ path: info.outputPath('threefm-report.png'), fullPage: true });
  const result = await page.request.get('/api/student/native-forms/results');
  expect((await result.json()).items.some((x: { formVersionId: string }) => x.formVersionId === form.id)).toBeTruthy();
  expect((await page.request.get(`/api/admin/native-forms/${form.id}/responses`)).status()).toBe(403);
  expect(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth)).toBeFalsy();
  await page.getByRole('button', { name: 'Sair', exact: true }).click();
  await expect(page.getByLabel('E-mail', { exact: true })).toBeVisible();
});
