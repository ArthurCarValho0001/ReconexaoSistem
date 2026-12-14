import { test, expect, type Page } from '@playwright/test';
import { openFixture } from './fixtureNavigation';
test.use({ ignoreHTTPSErrors: false });
const id = '11111111-1111-4111-8111-111111111111';
const initial = { id, title: 'Inicial fictício nativo', available: true };
const form = { id, activityId: 'inicial-ficticio', kind: 'initial', version: 1, revision: 2, status: 'published', attemptRevision: 0, answers: {}, completed: false, content: { title: initial.title, description: 'Fixture controlada, sem resposta oficial.', synthetic: true, dimensions: [], feedbacks: [], questions: [{ id: 'q1', title: 'Pergunta fictícia', type: 'short', required: true, options: [], weight: 1, reverse: false }] } };
async function fixture(page: Page, entry: object, role: 'aluno' | 'admin' = 'aluno') {
  await page.route('**/api/foundation', route => route.fulfill({ json: { status: 'ready' } }));
  await page.route('**/api/auth/session', route => route.fulfill({ json: { id: 'FICTICIO_LOCAL', email: `${role}@example.test`, role } }));
  await page.route('**/api/auth/csrf', route => route.fulfill({ json: { token: 'FICTICIO_TEST_ONLY' } }));
  await page.route('**/api/student/learning/access', route => route.fulfill({ json: { warning: null } }));
  await page.route('**/api/admin/catalog', route => route.fulfill({ json: { modules: [], lessons: [], materials: [] } }));
  await page.route('**/api/student/entry', route => route.fulfill({ json: entry }));
  await page.route('**/api/pontos/meus', route => route.fulfill({ json: { balance: 0, target: 200, recent: [] } }));
  await page.route('**/api/admin/relatos*', route => route.fulfill({ json: { items: [], nextCursor: null } }));
  await openFixture(page);
  await expect(page.getByRole('heading', { name: 'Sua conta', exact: true })).toBeVisible();
}

test('fixture: gate fechado mantém conta e ajuda sem integração externa ou relatos', async ({ page }) => {
  const external: string[] = []; page.on('request', r => { if (/accounts\.google|docs\.google/.test(r.url())) external.push(r.url()); });
  await fixture(page, { initialCompleted: false, status: 'initial_not_configured', nativeInitial: null });
  await expect(page.getByText('O questionário inicial ainda não foi disponibilizado. Procure a administração.')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Ajuda e regularização de acesso' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Seus pontos' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: /Google/ })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Sair', exact: true })).toBeVisible();
  await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0); expect(external).toEqual([]);
});

test('fixture: abrir inicial consulta a versão nativa sem concluir por abertura', async ({ page }) => {
  let opened = 0; let submitted = 0;
  await page.route(`**/api/student/native-forms/${id}`, route => { opened++; return route.fulfill({ json: form }); });
  await page.route(`**/api/student/native-forms/${id}/submit`, route => { submitted++; return route.fulfill({ json: { completed: true } }); });
  await fixture(page, { initialCompleted: false, status: 'initial_required', nativeInitial: initial });
  await page.getByRole('button', { name: 'Responder inicial no Reconexão' }).click();
  await expect(page.getByRole('heading', { name: initial.title })).toBeVisible(); expect(opened).toBe(1); expect(submitted).toBe(0);
  await page.getByRole('button', { name: 'Voltar aos formulários' }).click();
  await expect(page.getByRole('button', { name: 'Responder inicial no Reconexão' })).toBeVisible();
  await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0);
});

test('fixture: acompanhamento permanece indisponível conforme decisão do servidor', async ({ page }) => {
  await fixture(page, { initialCompleted: true, status: 'completed', nativeInitial: null });
  await expect(page.getByLabel('Seu relato', { exact: true })).toBeVisible();
  await page.route('**/api/student/native-forms', route => route.fulfill({ json: { items: [{ ...form, kind: 'followup', title: 'Acompanhamento de 30 dias', available: false, reason: 'followup_not_available' }], hasMore: false } }));
  await page.getByRole('button', { name: 'Formulários', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Acompanhamento de 30 dias' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Responder formulário' })).toBeDisabled();
});

test('fixture: falha na conferência fecha funções e mantém ajuda', async ({ page }) => {
  await fixture(page, { initialCompleted: true, status: 'completed', nativeInitial: null });
  await expect(page.getByLabel('Seu relato', { exact: true })).toBeVisible();
  await page.route('**/api/student/entry', route => route.fulfill({ status: 503, json: {} }));
  await page.getByRole('button', { name: 'Atualizar liberação' }).click();
  await expect(page.getByRole('alert')).toContainText('Não foi possível conferir a liberação.');
  await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0);
  await expect(page.getByRole('heading', { name: 'Ajuda e regularização de acesso' })).toBeVisible();
});

test('fixture: painel móvel mostra saldo, meta e Day no motor nativo', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 780 });
  await fixture(page, { initialCompleted: true, status: 'completed', nativeInitial: null });
  await expect(page.getByText('Nenhum ponto registrado até agora.')).toBeVisible();
  await page.route('**/api/pontos/meus', route => route.fulfill({ json: { balance: 210, target: 200, recent: [{ id: '1', points: 10, label: 'Reconexão Day', grantedAt: '2026-12-04T16:00:00Z' }] } }));
  await page.reload();
  await expect(page.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '200');
  await expect(page.getByRole('progressbar')).toHaveAttribute('aria-valuetext', /210 pontos/);
  await page.route('**/api/student/native-forms', route => route.fulfill({ json: { items: [{ ...form, kind: 'day', title: 'Reconexão Day', dayDate: '2026-12-04', available: true }], hasMore: false } }));
  await page.getByRole('button', { name: 'Formulários', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Reconexão Day' })).toBeVisible();
  await expect(page.getByText('Data de Brasília: 04/12/2026')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Responder formulário' })).toBeEnabled();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
});

test('fixture: inicial fora da janela não pode ser aberto pela Home', async ({ page }) => {
  await fixture(page, { initialCompleted: false, status: 'initial_required', nativeInitial: { ...initial, available: false } });
  await expect(page.getByRole('button', { name: 'Responder inicial no Reconexão' })).toBeDisabled();
  await expect(page.getByText('Aguarde a disponibilidade do questionário no Reconexão ou procure a administração.')).toBeVisible();
});

test('fixture: admin mantém indicadores e relatos sem menus da integração removida', async ({ page }) => {
  await fixture(page, {}, 'admin');
  await expect(page.getByRole('button', { name: /Google/ })).toHaveCount(0);
  await page.route('**/api/admin/dashboard', route => route.fulfill({ json: { students: 4, initialCompleted: 3, pointsTargetReached: 1, withoutRecentPoints: 2 } }));
  await page.getByRole('button', { name: 'Indicadores', exact: true }).click();
  await expect(page.getByRole('progressbar', { name: 'Concluíram o questionário inicial' })).toHaveAttribute('value', '3');
  await expect(page.getByRole('progressbar', { name: 'Sem pontuação registrada nos últimos 30 dias' })).toHaveAttribute('value', '2');
  await expect(page.getByRole('progressbar', { name: 'Atingiram a meta de pontos do Reconexão II' })).toHaveAttribute('value', '1');
  await page.getByRole('button', { name: 'Relatos dos alunos', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Relatos dos alunos', exact: true })).toBeVisible();
});

for (const [label, malformed] of [
  ['boolean inválido', { initialCompleted: 'false', status: 'initial_required', nativeInitial: initial }],
  ['inicial inválido', { initialCompleted: true, status: 'completed', nativeInitial: { ...initial, available: 'true' } }],
  ['inicial ausente', { initialCompleted: false, status: 'initial_required', nativeInitial: null }],
] as const) test(`fixture: DTO malformado fecha acesso (${label})`, async ({ page }) => {
  await fixture(page, { initialCompleted: true, status: 'completed', nativeInitial: null });
  await expect(page.getByLabel('Seu relato', { exact: true })).toBeVisible();
  await page.route('**/api/student/entry', route => route.fulfill({ json: malformed }));
  await page.getByRole('button', { name: 'Atualizar liberação' }).click();
  await expect(page.getByRole('alert')).toContainText('Não foi possível conferir a liberação.');
  await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0);
  await expect(page.getByRole('heading', { name: 'Ajuda e regularização de acesso' })).toBeVisible();
});
