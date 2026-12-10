import { test, expect, type Page } from '@playwright/test';

import { openFixture } from './fixtureNavigation';

test.use({ ignoreHTTPSErrors: false });

const registrationId = '11111111-1111-4111-8111-111111111111';
const initial = { activityId: 'inicial-ficticio', registrationId, version: 1, available: true, formUrl: 'https://docs.google.com/forms/d/e/FICTICIO/viewform' };

async function fixture(page: Page, entry: object, role: 'aluno' | 'admin' = 'aluno') {
  await page.route('**/api/foundation', route => route.fulfill({ json: { status: 'ready' } }));
  await page.route('**/api/auth/session', route => route.fulfill({ json: { id: 'FICTICIO_LOCAL', email: `${role}@example.test`, role } }));
  await page.route('**/api/auth/csrf', route => route.fulfill({ json: { token: 'FICTICIO_TEST_ONLY' } }));
  await page.route('**/api/student/learning/access', route => route.fulfill({ json: { warning: null } }));
  await page.route('**/api/admin/catalog', route => route.fulfill({ json: { modules: [], lessons: [], materials: [] } }));
  await page.route('**/api/student/entry', route => route.fulfill({ json: entry }));
  await page.route('**/api/pontos/meus', route => route.fulfill({ json: { balance: 0, target: 200, recent: [] } }));
  await page.route('**/api/google/link', route => route.fulfill({ json: { linked: true, email: 'ficticio@gmail.com' } }));
  await page.route('**/api/admin/google/forms/status', route => route.fulfill({ json: { status: 'authorized' } }));
  await page.route('**/api/admin/google/forms/catalog', route => route.fulfill({ json: { items: [] } }));
  await page.route('**/api/admin/relatos*', route => route.fulfill({ json: { items: [], nextCursor: null } }));
  await openFixture(page);
  await expect(page.getByRole('heading', { name: 'Sua conta', exact: true })).toBeVisible();
}

test('fixture: gate fechado mantém conta, vínculo e ajuda sem relatos ou respostas próprias', async ({ page }) => {
  await fixture(page, { initialCompleted: false, status: 'initial_not_configured', initial: null, followUps: [] });
  await expect(page.getByText('O questionário inicial ainda não foi disponibilizado. Procure a administração.')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Ajuda e regularização de acesso' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Seus pontos' })).toHaveCount(0);
  await page.getByRole('button', { name: 'Vínculo Google' }).click();
  await expect(page.getByRole('heading', { name: 'Sua conta Google' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Sair', exact: true })).toBeVisible();
  await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Ver respostas importadas' })).toHaveCount(0);
});

test('fixture: abrir inicial revalida no servidor e navega sem concluir pelo retorno', async ({ page }) => {
  let opened = 0;
  await page.route(`**/api/student/forms/${registrationId}/open`, route => { opened++; return route.fulfill({ json: { formUrl: initial.formUrl } }); });
  await page.route('https://docs.google.com/forms/d/e/FICTICIO/viewform', route => route.fulfill({ contentType: 'text/html; charset=utf-8', body: '<h1>Formulário fictício de teste</h1>' }));
  await fixture(page, { initialCompleted: false, status: 'initial_required', initial, followUps: [] });
  await page.getByRole('button', { name: 'Abrir questionário inicial' }).click();
  await expect(page.getByRole('heading', { name: 'Formulário fictício de teste' })).toBeVisible();
  expect(opened).toBe(1);
  await page.goBack();
  await expect(page.getByRole('button', { name: 'Abrir questionário inicial' })).toBeVisible();
  await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0);
});

test('fixture: inicial concluído libera relatos e acompanhamento continua sujeito à data', async ({ page }) => {
  await fixture(page, { initialCompleted: true, status: 'completed', initial: { ...initial, available: false, formUrl: null }, followUps: [
    { ...initial, activityId: 'acompanhamento-ficticio', available: false, formUrl: null, completed: false, availableAt: '2026-12-05T18:30:00Z' },
  ] });
  await expect(page.getByLabel('Seu relato', { exact: true })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Abrir acompanhamento' })).toBeDisabled();
  await expect(page.getByText('Liberação em 05/12/2026, 15:30:00 (Brasília).')).toBeVisible();
});

test('fixture: falha na conferência fecha funções e mantém ajuda', async ({ page }) => {
  await fixture(page, { initialCompleted: true, status: 'completed', initial: null, followUps: [] });
  await expect(page.getByLabel('Seu relato', { exact: true })).toBeVisible();
  await page.route('**/api/student/entry', route => route.fulfill({ status: 503, json: {} }));
  await page.getByRole('button', { name: 'Atualizar liberação' }).click();
  await expect(page.getByRole('alert')).toContainText('Não foi possível conferir a liberação.');
  await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0);
  await expect(page.getByRole('heading', { name: 'Ajuda e regularização de acesso' })).toBeVisible();
});

test('fixture: painel móvel mostra saldo próprio, meta e atividade Day', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 780 });
  await fixture(page, { initialCompleted: true, status: 'completed', initial: null, followUps: [],
    day: { date: '2026-12-04', completed: false, forms: [{ ...initial, activityId: 'day-ficticio' }] },
  });
  await expect(page.getByText('Nenhum ponto registrado até agora.')).toBeVisible();
  await page.route('**/api/pontos/meus', route => route.fulfill({ json: {
    balance: 210, target: 200, recent: [{ id: '1', points: 10, label: 'Reconexão Day', grantedAt: '2026-12-04T16:00:00Z' }],
  } }));
  await page.reload();
  await expect(page.getByRole('progressbar')).toHaveAttribute('aria-valuenow', '200');
  await expect(page.getByRole('progressbar')).toHaveAttribute('aria-valuetext', /210 pontos/);
  await expect(page.getByRole('heading', { name: 'Últimas pontuações' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Abrir Reconexão Day' })).toBeEnabled();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
});

test('fixture: admin cadastra tipo distinto sem acionar Google ou perder consulta', async ({ page }) => {
  await fixture(page, {}, 'admin');
  const submitted: object[] = [];
  await page.route('**/api/admin/google/forms/catalog', route => {
    if (route.request().method() === 'POST') {
      submitted.push(route.request().postDataJSON());
      return route.fulfill({ status: 201, json: { id: registrationId, status: 'active' } });
    }
    return route.fulfill({ json: { items: [] } });
  });
  await expect(page.getByRole('heading', { name: 'Questionário inicial', exact: true })).toHaveCount(0);
  await page.getByRole('button', { name: 'Google Forms', exact: true }).click();
  await page.getByLabel('Tipo de questionário').selectOption('followup');
  await expect(page.getByText('Use uma atividade própria para cada acompanhamento.', { exact: false })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Cadastrar questionário', exact: true })).toBeDisabled();
  await expect(page.getByRole('button', { name: 'Autorizar conta proprietária' })).toBeVisible();
  await page.getByLabel('ID do formulário na URL de edição', { exact: true }).fill('FICTICIO_FOLLOWUP');
  await page.getByLabel('Identificação da atividade', { exact: true }).fill('acompanhamento-ficticio');
  await page.getByLabel('Conferi as perguntas obrigatórias, e-mails verificados', { exact: false }).check();
  await page.getByRole('button', { name: 'Cadastrar questionário', exact: true }).click();
  await expect(page.getByText('Questionário cadastrado. Nenhuma resposta foi enviada.', { exact: true })).toBeVisible();
  expect(submitted).toEqual([{ formId: 'FICTICIO_FOLLOWUP', activityId: 'acompanhamento-ficticio', version: 1, kind: 'followup', dayDate: null, moduleId: null, lessonId: null, operatorConfirmed: true }]);
});

test('fixture: admin consulta indicadores e volta aos relatos', async ({ page }) => {
  await fixture(page, {}, 'admin');
  await page.route('**/api/admin/dashboard', route => route.fulfill({ json: {
    students: 4, initialCompleted: 3, pointsTargetReached: 1, withoutRecentPoints: 2,
  } }));
  await page.getByRole('button', { name: 'Indicadores', exact: true }).click();
  await expect(page.getByRole('progressbar', { name: 'Concluíram o questionário inicial' })).toHaveAttribute('value', '3');
  await expect(page.getByRole('progressbar', { name: 'Sem pontuação registrada nos últimos 30 dias' })).toHaveAttribute('value', '2');
  await expect(page.getByRole('progressbar', { name: 'Atingiram a meta de pontos do Reconexão II' })).toHaveAttribute('value', '1');
  await page.getByRole('button', { name: 'Relatos dos alunos', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Relatos dos alunos', exact: true })).toBeVisible();
});

for (const malformed of [
  { initialCompleted: 'false', status: 'initial_required', initial, followUps: [] },
  { initialCompleted: true, status: 'completed', initial: null, followUps: null },
]) {
  test(`fixture: DTO malformado fecha acesso (${typeof malformed.initialCompleted === 'string' ? 'boolean inválido' : 'lista inválida'})`, async ({ page }) => {
    await fixture(page, { initialCompleted: true, status: 'completed', initial: null, followUps: [] });
    await expect(page.getByLabel('Seu relato', { exact: true })).toBeVisible();
    await page.route('**/api/student/entry', route => route.fulfill({ json: malformed }));
    await page.getByRole('button', { name: 'Atualizar liberação' }).click();
    await expect(page.getByRole('alert')).toContainText('Não foi possível conferir a liberação.');
    await expect(page.getByLabel('Seu relato', { exact: true })).toHaveCount(0);
    await expect(page.getByRole('heading', { name: 'Ajuda e regularização de acesso' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Sair', exact: true })).toBeVisible();
  });
}
