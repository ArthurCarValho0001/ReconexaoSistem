import { test, expect, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { submitLogin } from './realLogin';
import { openFixture } from './fixtureNavigation';

// 3FM com Propósito. Os cenários "API real" usam a fixture SINTÉTICA do ambiente Test
// (tests/Reconexao.E2EFixtures, `test-entry-prepare`); nada aqui é o instrumento oficial.
const password: string = JSON.parse(readFileSync(fileURLToPath(new URL('../../../local-data/auth-test.json', import.meta.url)), 'utf8')).password;

function watch(page: Page) {
  const problems: string[] = [];
  // Erros de rede aparecem também como 'Failed to load resource' no console; são avaliados pela URL abaixo.
  page.on('console', message => { if (message.type() === 'error' && !message.text().startsWith('Failed to load resource')) problems.push('console: ' + message.text()); });
  page.on('pageerror', error => problems.push('pageerror: ' + error.message));
  page.on('response', response => {
    const url = new URL(response.url());
    // 401 em /api/auth/session antes do login é o fluxo normal de sessão ausente.
    if (url.pathname.startsWith('/api/') && response.status() >= 400 && !(url.pathname === '/api/auth/session' && response.status() === 401))
      problems.push(`HTTP ${response.status()} ${url.pathname}`);
  });
  return problems;
}

async function login(page: Page, email: string) {
  await page.goto('/');
  await submitLogin(page, email, password);
  await page.getByRole('button', { name: '3FM com Propósito', exact: true }).click();
  await expect(page.getByRole('heading', { name: '3FM com Propósito', level: 1 })).toBeVisible();
}

test.describe('API real (Test)', () => {
  test.beforeAll(async ({ request }) => {
    await expect.poll(async () => (await request.get('/api/foundation')).status(), { timeout: 15000 }).toBe(200);
  });

  test('aluno A vê somente a própria devolutiva com radar, barras, faixas, destaques e +10', async ({ page }) => {
    const problems = watch(page);
    await login(page, 'aluno.a@example.test');
    await expect(page.getByText('+10 pontos confirmados pela conclusão do 3FM.')).toBeVisible();
    await expect(page.getByRole('img', { name: 'Gráfico radar dos quatro pilares' })).toBeVisible();
    const pillars = page.getByRole('list', { name: 'Resultados dos pilares' });
    await expect(pillars.getByRole('listitem')).toHaveCount(4);
    await expect(pillars).toContainText('Fé85,00% · Plenitude');
    await expect(pillars).toContainText('Forma72,50% · Fortalecimento');
    await expect(pillars).toContainText('Força67,50% · Fortalecimento');
    await expect(pillars).toContainText('Mudança50,00% · Desenvolvimento');
    await expect(page.getByRole('list', { name: 'Resultados das dimensões' }).getByRole('listitem')).toHaveCount(5);
    await expect(page.getByText('Principais destaques: Fé')).toBeVisible();
    await expect(page.getByText('Oportunidades de desenvolvimento: Mudança')).toBeVisible();
    await expect(page.getByText(/Não é diagnóstico/)).toBeVisible();
    await expect(page.getByText('Frequentemente')).toHaveCount(0);
    // Mesma sessão do aluno não alcança rotas administrativas nem resultados de terceiros.
    expect((await page.request.get('/api/admin/3fm/results')).status()).toBe(403);
    expect((await page.request.get('/api/admin/3fm/forms')).status()).toBe(403);
    const own = await (await page.request.get('/api/student/3fm')).json();
    expect(JSON.stringify(own)).not.toMatch(/numerator|answers|@example\.test/);
    await page.getByRole('button', { name: 'Visão geral' }).click();
    await expect(page.getByText('3FM com Propósito', { exact: true }).first()).toBeVisible();
    expect(problems).toEqual([]);
  });

  test('aluno B sem inicial não acessa o 3FM e não vê dados de A', async ({ page }) => {
    const problems = watch(page);
    await login(page, 'aluno.b@example.test');
    await expect(page.getByRole('status').filter({ hasText: 'Conclua o questionário inicial para acessar o 3FM com Propósito.' })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Tentar novamente' })).toHaveCount(0);
    await expect(page.getByText('85,00%')).toHaveCount(0);
    expect((await page.request.get('/api/student/3fm')).status()).toBe(403);
    expect((await page.request.get('/api/admin/3fm/results')).status()).toBe(403);
    expect(problems).toEqual(['HTTP 403 /api/student/3fm']);
  });

  test('admin copia versão, valida, simula, publica nova versão e consulta resultados', async ({ page }) => {
    const problems = watch(page);
    await login(page, 'admin@example.test');
    const instrument = page.getByRole('listitem').filter({ hasText: '3FM SINTÉTICO — fixture E2E, não oficial' });
    await expect(instrument).toContainText('(sintética de teste)');
    await instrument.getByRole('button', { name: 'Configurar' }).click();
    await expect(page.getByRole('heading', { name: /Configuração · 3FM SINTÉTICO/ })).toBeVisible();
    const versionOne = page.getByRole('listitem').filter({ hasText: /^Versão 1 · sintética de teste/ });
    await versionOne.getByRole('button', { name: 'Ver configuração' }).click();
    await expect(page.getByText(/Perguntas: 40; pesos diferentes de 1: 0/)).toBeVisible();
    await versionOne.getByRole('button', { name: 'Copiar para o rascunho' }).click();
    await expect(page.getByText('Há alterações não salvas.')).toBeVisible();

    // Peso inválido é recusado pela validação do servidor; correção torna o rascunho publicável.
    await page.getByText(/^Perguntas e alternativas/).click();
    const weight = page.getByLabel('Peso da pergunta q01');
    await weight.fill('0');
    await page.getByRole('button', { name: 'Salvar rascunho' }).click();
    await expect(page.getByRole('alert').filter({ hasText: 'Peso inválido' })).toBeVisible();
    await weight.fill('2');
    await page.getByRole('button', { name: 'Salvar rascunho' }).click();
    await expect(page.getByText('Rascunho salvo e válido para publicação.')).toBeVisible();

    await page.getByText('Simulação de resultados').click();
    await page.getByRole('button', { name: 'Todas com valor 3' }).click();
    await page.getByRole('button', { name: 'Simular', exact: true }).click();
    const exact = page.getByRole('table').filter({ hasText: 'Numerador' }).first();
    await expect(exact.getByRole('row', { name: /Pilar Fé 10 33 44 75,00% Fortalecimento/ })).toBeVisible();

    const publish = page.getByRole('button', { name: 'Publicar nova versão' });
    await expect(publish).toBeDisabled();
    await page.getByLabel(/Revisei a configuração/).check();
    await publish.click();
    await expect(page.getByText(/Versão \d+ publicada\. Ela não pode ser alterada/)).toBeVisible();
    await expect(page.getByRole('listitem').filter({ hasText: /^Versão 1 · sintética de teste/ })).toBeVisible();

    const row = page.getByRole('row').filter({ hasText: 'aluno.a@example.test' });
    await expect(row).toContainText('85,00% · Plenitude');
    await row.getByRole('button', { name: 'Detalhar' }).click();
    await expect(page.getByText('Integridade do resultado conferida.')).toBeVisible();
    await expect(page.getByRole('row', { name: /Pilar Fé 10 34 40 85,00% Plenitude/ }).first()).toBeVisible();
    expect(problems).toEqual([]);
  });

  test('relatório do aluno é legível em celular sem rolagem horizontal', async ({ page }) => {
    await page.setViewportSize({ width: 375, height: 812 });
    await login(page, 'aluno.a@example.test');
    await expect(page.getByRole('img', { name: 'Gráfico radar dos quatro pilares' })).toBeVisible();
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
    expect(overflow).toBeLessThanOrEqual(0);
  });
});

test.describe('estados (respostas simuladas da API)', () => {
  async function fixture(page: Page, body: unknown, status = 200) {
    await page.route('**/api/foundation', route => route.fulfill({ json: { status: 'ready' } }));
    await page.route('**/api/auth/session', route => route.fulfill({ json: { id: 'FICTICIO_LOCAL', email: 'aluno@example.test', role: 'aluno' } }));
    await page.route('**/api/auth/csrf', route => route.fulfill({ json: { token: 'FICTICIO_TEST_ONLY' } }));
    await page.route('**/api/student/learning/access', route => route.fulfill({ json: { warning: null } }));
    await page.route('**/api/student/entry', route => route.fulfill({ json: { initialCompleted: true, status: 'completed', initial: null, followUps: [] } }));
    await page.route('**/api/pontos/meus', route => route.fulfill({ json: { balance: 0, target: 200, recent: [] } }));
    await page.route('**/api/relatos*', route => route.fulfill({ json: { items: [] } }));
    await page.route('**/api/student/3fm', route => route.fulfill({ status, json: body }));
    await openFixture(page);
    await page.getByRole('button', { name: '3FM com Propósito', exact: true }).click();
  }
  const score = (key: string, name: string, display: string, band: string, bandIndex: number, roundedAtBoundary = false) =>
    ({ key, name, display, band, bandIndex, text: 'Texto-base sintético.', roundedAtBoundary });

  test('indisponível, processando e falha com nova tentativa', async ({ page }) => {
    await fixture(page, { status: 'unavailable' });
    await expect(page.getByText('O 3FM com Propósito está em preparação e ainda não pode ser respondido.')).toBeVisible();
    await page.unroute('**/api/student/3fm');
    await page.route('**/api/student/3fm', route => route.fulfill({ status: 500, json: {} }));
    await page.getByRole('button', { name: 'Visão geral' }).click();
    await page.getByRole('button', { name: '3FM com Propósito', exact: true }).click();
    await expect(page.getByRole('alert').filter({ hasText: 'Não foi possível carregar o 3FM agora.' })).toBeVisible();
    await page.unroute('**/api/student/3fm');
    await page.route('**/api/student/3fm', route => route.fulfill({ json: { status: 'processing' } }));
    await page.getByRole('button', { name: 'Tentar novamente' }).click();
    await expect(page.getByText(/Sua resposta foi recebida/)).toBeVisible();
  });

  test('pendente sem vínculo Google mantém botão bloqueado e explica o motivo', async ({ page }) => {
    await fixture(page, { status: 'pending', registrationId: '11111111-1111-4111-8111-111111111111', available: false, reason: 'google_link_required' });
    await expect(page.getByRole('button', { name: 'Responder ao 3FM' })).toBeDisabled();
    await expect(page.getByText('Vincule sua conta Google antes de responder ao 3FM.')).toBeVisible();
    await expect(page.getByText(/concede 10 pontos, uma única vez/)).toBeVisible();
  });

  test('empate total e arredondamento em fronteira são explicados', async ({ page }) => {
    const pillars = [score('fe', 'Fé', '20.00', 'Despertar', 0, true), score('forma', 'Forma', '20.00', 'Despertar', 0, true),
      score('forca', 'Força', '20.00', 'Despertar', 0, true), score('mudanca', 'Mudança', '20.00', 'Despertar', 0, true)];
    const dimensions = [1, 2, 3, 4, 5].map(i => score('d' + i, 'Dimensão sintética ' + i, '50.00', 'Desenvolvimento', 2));
    await fixture(page, { status: 'completed', title: 'Fixture', versionNumber: 1, completedAt: '2026-12-13T12:00:00Z', pointsAwarded: 10,
      result: { pillars, dimensions, highlights: { pillars: pillars.map(p => p.key), dimensions: dimensions.map(d => d.key) },
        opportunities: { pillars: pillars.map(p => p.key), dimensions: dimensions.map(d => d.key) } } });
    await expect(page.getByText('Pilares em equilíbrio:')).toBeVisible();
    await expect(page.getByText(/O resultado exato ficou um pouco abaixo desse limite/).first()).toBeVisible();
    await expect(page.getByText('Principais destaques:')).toHaveCount(0);
  });

  test('resposta malformada da API não é exibida', async ({ page }) => {
    await fixture(page, { status: 'completed', result: { pillars: 'x' } });
    await expect(page.getByRole('alert').filter({ hasText: 'Não foi possível carregar o 3FM agora.' })).toBeVisible();
  });
});
