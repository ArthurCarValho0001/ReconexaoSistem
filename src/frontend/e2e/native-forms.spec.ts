import { expect, test, type Page } from '@playwright/test';
import { openFixture } from './fixtureNavigation';
const id = '11111111-1111-4111-8111-111111111111';
const definition = () => ({ id, activityId: 'FICTICIO-native', kind: 'common', version: 1, status: 'published', revision: 2, content: { title: 'Instrumento sintético de interface', description: 'Fixture controlada; não é prova de integração.', synthetic: true, dimensions: [], feedbacks: [], questions: [
  { id: 'short', title: 'Texto de exemplo', type: 'short', required: true, options: [], weight: 1, reverse: false },
  { id: 'long', title: 'Relato de exemplo', type: 'long', required: false, options: [], weight: 1, reverse: false },
  { id: 'single', title: 'Escolha uma opção', type: 'single', required: true, options: [{ id: 'a', label: 'Alternativa A' }, { id: 'b', label: 'Alternativa B' }], weight: 1, reverse: false },
  { id: 'multiple', title: 'Escolha várias opções', type: 'multiple', required: false, options: [{ id: 'a', label: 'Item A' }, { id: 'b', label: 'Item B' }], weight: 1, reverse: false },
  { id: 'boolean', title: 'Concorda?', type: 'boolean', required: true, options: [], weight: 1, reverse: false },
  { id: 'scale', title: 'Escala decimal', type: 'scale', required: true, options: [], min: -1000, max: 1000, weight: 1, reverse: false },
] }, available: true, completed: false, attemptRevision: 0, answers: {} });
async function fixture(page: Page, role: 'admin' | 'aluno', form = definition(), hasMore = false) {
  await page.route('**/api/**', async route => {
    const path = new URL(route.request().url()).pathname;
    const json = path === '/api/auth/session' ? { id, role, email: `${role}@example.test` } : path === '/api/auth/csrf' ? { token: 'FICTICIO_INTERFACE' } : path === '/api/foundation' ? { status: 'ready' } : path.endsWith('/native-forms') ? { items: [form], hasMore } : path.endsWith('/native-forms/' + id) ? form : path === '/api/student/entry' ? { initialCompleted: true, status: 'completed', nativeInitial: null } : path === '/api/pontos/meus' ? { balance: 10, target: 200, recent: [] } : { items: [], nextCursor: null, initialCompleted: true };
    await route.fulfill({ json });
  });
  await openFixture(page);
  await page.getByRole('button', { name: 'Formulários', exact: true }).click();
}
test.afterEach(async ({ page }) => {
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
});
test('fixture controlada: todos os tipos, rascunho automático e envio confirmado', async ({ page }) => {
  await fixture(page, 'aluno'); let revision = 0; let drafts = 0; let submissions = 0;
  await page.route('**/api/student/native-forms/*/draft', route => { expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_INTERFACE'); expect(route.request().postDataJSON().revision).toBe(revision); drafts++; return route.fulfill({ json: { revision: ++revision } }); });
  await page.route('**/api/student/native-forms/*/submit', route => { const payload = route.request().postDataJSON(); expect(payload.revision).toBe(revision); expect(payload.answers.scale).toEqual(['999.5']); expect(payload.answers.boolean).toEqual(['false']); submissions++; return route.fulfill({ json: { completed: true, revision: ++revision } }); });
  await page.getByRole('button', { name: 'Responder formulário' }).click();
  await page.getByRole('group', { name: '1. Texto de exemplo *' }).getByRole('textbox').fill('Texto fictício');
  await page.getByRole('group', { name: '2. Relato de exemplo' }).getByRole('textbox').fill('Texto longo fictício');
  await page.getByLabel('Alternativa B', { exact: true }).check(); await page.getByLabel('Item A', { exact: true }).check(); await page.getByLabel('Item B', { exact: true }).check(); await page.getByLabel('Não', { exact: true }).check(); await page.getByLabel('Escolha de -1000 a 1000').fill('999.5');
  await expect(page.getByText('Rascunho salvo.', { exact: true })).toBeVisible(); expect(drafts).toBeGreaterThan(0);
  await page.getByRole('button', { name: 'Revisar envio definitivo' }).click(); expect(submissions).toBe(0); await page.getByRole('button', { name: 'Confirmar envio definitivo' }).click(); await expect(page.getByText(/Seu envio definitivo foi confirmado/)).toBeVisible(); expect(submissions).toBe(1); await expect(page.getByRole('textbox')).toHaveCount(0);
});
test('fixture controlada: falha de envio preserva respostas sem confirmação falsa', async ({ page }) => {
  const form = definition(); form.answers = {};
  await fixture(page, 'aluno', form);
  await page.route('**/api/student/native-forms/*/draft', route => route.fulfill({ json: { revision: 1 } }));
  await page.route('**/api/student/native-forms/*/submit', route => route.fulfill({ status: 400, json: { errors: ['answers_incomplete'] } }));
  await page.getByRole('button', { name: 'Responder formulário' }).click(); await page.getByRole('group', { name: '1. Texto de exemplo *' }).getByRole('textbox').fill('Preservar rascunho'); await expect(page.getByText('Rascunho salvo.', { exact: true })).toBeVisible(); await page.getByRole('button', { name: 'Revisar envio definitivo' }).click(); await page.getByRole('button', { name: 'Confirmar envio definitivo' }).click(); await expect(page.getByRole('alert')).toContainText('Responda a todas as perguntas obrigatórias'); await expect(page.getByRole('group', { name: '1. Texto de exemplo *' }).getByRole('textbox')).toHaveValue('Preservar rascunho');
});
test('fixture controlada: editor cria, reordena e simula sem envio oficial', async ({ page }) => {
  await fixture(page, 'admin'); let saved = definition(); let official = 0;
  await page.route('**/api/student/native-forms/*/submit', route => { official++; return route.fulfill({ status: 403 }); });
  await page.route('**/api/admin/native-forms', route => { if (route.request().method() !== 'POST') return route.fulfill({ json: { items: [] } }); saved = { ...definition(), ...route.request().postDataJSON(), id, revision: 1, status: 'draft' }; return route.fulfill({ json: saved }); });
  await page.route('**/api/admin/native-forms/*/save', route => { saved = { ...saved, ...route.request().postDataJSON(), revision: saved.revision + 1 }; return route.fulfill({ json: saved }); });
  await page.route('**/api/admin/native-forms/*/simulate', route => route.fulfill({ json: { valid: true } }));
  await page.getByRole('button', { name: 'Criar formulário' }).click(); await page.getByLabel('Identificador da atividade', { exact: true }).fill('fixture-editor'); await page.getByLabel('Título', { exact: true }).fill('Editor fictício');
  await page.getByRole('button', { name: 'Adicionar pergunta', exact: true }).click(); await page.getByRole('textbox', { name: 'Enunciado', exact: true }).fill('Pergunta um'); await page.getByRole('combobox', { name: 'Tipo de pergunta', exact: true }).selectOption('single'); await page.getByRole('button', { name: 'Adicionar alternativa', exact: true }).click(); await page.getByLabel('Alternativa 1', { exact: true }).fill('Primeira'); await page.getByRole('button', { name: 'Adicionar alternativa', exact: true }).click(); await page.getByLabel('Alternativa 2', { exact: true }).fill('Segunda'); await page.getByRole('button', { name: 'Subir alternativa 2', exact: true }).click();
  await page.getByRole('button', { name: 'Salvar rascunho', exact: true }).click(); await expect(page.getByText('Rascunho salvo.', { exact: true })).toBeVisible(); expect(saved.content.questions[0].options[0].label).toBe('Segunda'); await page.getByRole('button', { name: 'Pré-visualizar e simular', exact: true }).click(); await page.getByLabel('Segunda', { exact: true }).check(); await page.getByRole('button', { name: 'Simular preenchimento', exact: true }).click(); await expect(page.getByText(/Simulação validada/)).toBeVisible(); expect(official).toBe(0);
});
test('fixture controlada: mudar tipo limpa alternativas e inicializa escala', async ({ page }) => {
  const form = definition(); form.status = 'draft'; form.content.dimensions = null as unknown as []; form.content.feedbacks = null as unknown as [];
  await fixture(page, 'admin', form); await page.getByRole('button', { name: 'Gerenciar formulário' }).click();
  const group = page.getByRole('group', { name: 'Pergunta 3', exact: true }); await group.getByLabel('Tipo de pergunta').selectOption('scale'); await expect(group.getByLabel('Mínimo', { exact: true })).toHaveValue('0'); await expect(group.getByLabel('Máximo', { exact: true })).toHaveValue('10'); await expect(group.getByText('Alternativas', { exact: true })).toHaveCount(0);
});
test('fixture controlada: publicação inválida mostra orientação e preserva editor', async ({ page }) => {
  const form = definition(); form.status = 'draft'; await fixture(page, 'admin', form);
  await page.route('**/api/admin/native-forms/*/save', route => route.fulfill({ json: { ...form, revision: 3 } })); await page.route('**/api/admin/native-forms/*/publish', route => route.fulfill({ status: 400, json: { errors: ['day_five_questions'] } })); await page.getByRole('button', { name: 'Gerenciar formulário' }).click(); await page.getByRole('button', { name: 'Validar e publicar' }).click(); await expect(page.getByRole('alert')).toContainText('exatamente cinco perguntas'); await expect(page.getByLabel('Título', { exact: true })).toHaveValue(form.content.title);
});
test('fixture controlada: versão publicada imutável e respostas legíveis paginadas', async ({ page }) => {
  await fixture(page, 'admin'); await page.route('**/api/admin/native-forms/*/responses?*', route => route.fulfill({ json: { items: [{ id, email: 'ficticio@example.test', submittedAt: '2026-12-13T18:00:00Z', answers: { short: ['<script>texto literal</script>'], single: ['b'], boolean: ['false'] } }], hasMore: true } }));
  await page.getByRole('button', { name: 'Gerenciar formulário' }).click(); await expect(page.getByLabel('Título', { exact: true })).toBeDisabled(); await expect(page.getByRole('button', { name: 'Criar nova versão', exact: true })).toBeVisible(); await page.getByRole('button', { name: 'Consultar respostas' }).click(); await expect(page.getByText('<script>texto literal</script>', { exact: true })).toBeVisible(); await expect(page.getByText('Alternativa B', { exact: true })).toBeVisible(); await expect(page.getByRole('button', { name: 'Próximas respostas' })).toBeEnabled(); await page.getByRole('button', { name: 'Próximas respostas' }).click(); await expect(page.getByText('Página 2')).toBeVisible();
});
test('fixture controlada: conclusão não reexpõe respostas definitivas', async ({ page }) => {
  const form = definition(); form.completed = true; await fixture(page, 'aluno', form); await page.route('**/api/student/native-forms/' + id, route => route.fulfill({ json: { id, title: form.content.title, completed: true, activityId: form.activityId, version: 1, status: 'published', kind: 'common', revision: 2, answers: {} } })); await page.getByRole('button', { name: 'Ver conclusão' }).click(); await expect(page.getByText(/Seu envio definitivo foi confirmado/)).toBeVisible(); await expect(page.getByRole('textbox')).toHaveCount(0);
});
test('fixture controlada: relatório 3FM próprio oferece radar e alternativa textual', async ({ page }) => {
  await fixture(page, 'aluno'); const score = (key: string, name: string) => ({ key, name, percent: 50, display: 50, band: 'Desenvolvimento', text: 'Devolutiva educacional fictícia' }); await page.route('**/api/student/native-forms/results', route => route.fulfill({ json: { items: [{ id, title: '3FM sintético', version: 1, submittedAt: '2026-12-13T18:00:00Z', result: { general: score('general', 'Geral'), dimensions: [score('d1', 'Dimensão fictícia'), { ...score('d2', 'Dimensão forte'), percent: 75, display: 75, band: 'Fortalecimento' }], dimensionHighlights: ['d2'], dimensionOpportunities: ['d1'], pillars: [score('fe', 'Fé'), score('forma', 'Forma'), score('forca', 'Força'), score('mudanca', 'Mudança')], pillarHighlights: ['fe', 'forma', 'forca', 'mudanca'], pillarOpportunities: ['fe', 'forma', 'forca', 'mudanca'] } }] } })); await page.getByRole('button', { name: 'Meus resultados 3FM' }).click(); await expect(page.getByRole('img', { name: /Mapa dos pilares/ })).toBeVisible(); await expect(page.getByText('Fé: 50,00% · Desenvolvimento', { exact: true })).toBeVisible(); await expect(page.getByText('Pilares em equilíbrio:', { exact: true })).toBeVisible(); await expect(page.locator('p').filter({ hasText: /^Destaques:/ })).toHaveCount(0); await expect(page.locator('p').filter({ hasText: /^Dimensões em destaque:/ })).toContainText('Dimensão forte'); await expect(page.locator('p').filter({ hasText: /^Dimensões com mais espaço para crescer:/ })).toContainText('Dimensão fictícia'); await expect(page.getByRole('meter')).toHaveCount(6);
});


for (const role of ['admin', 'aluno'] as const) test(`fixture controlada: paginação de formulários para ${role}`, async ({ page }) => {
  await fixture(page, role, definition(), true);
  await page.route(`**/api/${role === 'admin' ? 'admin' : 'student'}/native-forms?page=1`, route => route.fulfill({ json: { items: [{ ...definition(), id: '22222222-2222-4222-8222-222222222222', title: 'Segunda página fictícia' }], hasMore: false } }));
  await page.getByRole('button', { name: 'Próximos formulários' }).click(); await expect(page.getByText('Página 2', { exact: true })).toBeVisible(); await expect(page.getByRole('heading', { name: 'Segunda página fictícia' })).toBeVisible(); await expect(page.getByRole('button', { name: 'Próximos formulários' })).toBeDisabled(); await page.getByRole('button', { name: 'Formulários anteriores' }).click(); await expect(page.getByText('Página 1', { exact: true })).toBeVisible();
});
test('fixture controlada: Home abre o questionário inicial nativo', async ({ page }) => {
  const form = definition(); form.kind = 'initial'; await fixture(page, 'aluno', form);
  await page.route('**/api/student/entry', route => route.fulfill({ json: { initialCompleted: false, status: 'initial_required', nativeInitial: { id, title: form.content.title, available: true } } }));
  await page.getByRole('button', { name: 'Visão geral', exact: true }).click(); await expect(page.getByText('O questionário inicial ainda não foi disponibilizado. Procure a administração.')).toHaveCount(0); await page.getByRole('button', { name: 'Responder inicial no Reconexão' }).click(); await expect(page.getByRole('heading', { name: form.content.title })).toBeVisible(); await expect(page.getByRole('textbox')).toHaveCount(2);
});
test('fixture controlada: catálogo abre exercício nativo do módulo e da aula', async ({ page }) => {
  await fixture(page, 'aluno'); await page.route('**/api/student/catalog', route => route.fulfill({ json: { modules: [{ id: 'm1', level: 1, title: 'Módulo fictício', description: '', position: 0, published: true }], lessons: [{ id: 'l1', moduleId: 'm1', title: 'Aula fictícia', description: '', published: true, archived: false, position: 0, videoId: null }], materials: [], nativeExercises: [{ id, activityId: 'Exercício do módulo', moduleId: 'm1', lessonId: null, completed: false }, { id: '22222222-2222-4222-8222-222222222222', activityId: 'Exercício da aula', moduleId: null, lessonId: 'l1', completed: true }] } }));
  await page.getByRole('button', { name: 'Conteúdos', exact: true }).click(); await expect(page.getByText('Exercício no Reconexão · Exercício da aula · Concluído', { exact: true })).toBeVisible(); await page.getByRole('button', { name: 'Responder exercício no Reconexão' }).click(); await expect(page.getByRole('heading', { name: definition().content.title })).toBeVisible(); await page.getByRole('button', { name: 'Voltar aos formulários' }).click(); await expect(page.getByRole('heading', { name: 'Módulo fictício' })).toBeVisible();
});
test('fixture controlada: trocar categoria para 3FM preserva enunciado e impõe escolha única', async ({ page }) => {
  await fixture(page, 'admin'); await page.getByRole('button', { name: 'Criar formulário' }).click(); await page.getByRole('button', { name: 'Adicionar pergunta', exact: true }).click(); await page.getByRole('textbox', { name: 'Enunciado', exact: true }).fill('Enunciado sintético preservado'); await page.getByRole('combobox', { name: 'Tipo de pergunta', exact: true }).selectOption('multiple'); await page.getByRole('button', { name: 'Adicionar alternativa', exact: true }).click(); await page.getByLabel('Alternativa 1', { exact: true }).fill('Alternativa anterior'); await page.getByRole('checkbox', { name: 'Resposta obrigatória', exact: true }).uncheck(); await page.getByRole('combobox', { name: 'Categoria', exact: true }).selectOption('threefm'); await expect(page.getByRole('textbox', { name: 'Enunciado', exact: true })).toHaveValue('Enunciado sintético preservado'); await expect(page.getByRole('combobox', { name: 'Tipo de pergunta', exact: true })).toHaveValue('single'); await expect(page.getByRole('checkbox', { name: 'Resposta obrigatória', exact: true })).toBeChecked(); await expect(page.getByLabel('Alternativa 1', { exact: true })).toHaveCount(0);
});
test('fixture controlada: administrador seleciona vínculos pelo título e apenas um destino', async ({ page }) => {
  await fixture(page, 'admin'); await page.route('**/api/admin/catalog', route => route.fulfill({ json: { modules: [{ id: 'm1', title: 'Módulo pelo nome' }], lessons: [{ id: 'l1', moduleId: 'm1', title: 'Aula pelo nome' }] } })); await page.getByRole('button', { name: 'Criar formulário' }).click(); await page.getByLabel('Módulo do exercício (opcional)').selectOption({ label: 'Módulo pelo nome' }); await expect(page.getByLabel('Módulo do exercício (opcional)')).toHaveValue('m1'); await page.getByLabel('Aula do exercício (opcional)').selectOption({ label: 'Módulo pelo nome · Aula pelo nome' }); await expect(page.getByLabel('Módulo do exercício (opcional)')).toHaveValue(''); await expect(page.getByLabel('Aula do exercício (opcional)')).toHaveValue('l1');
});

test('fixture controlada: histórico próprio possui navegação entre páginas', async ({ page }) => {
  await fixture(page, 'aluno'); await page.route('**/api/student/native-forms/results', route => route.fulfill({ json: { items: [], hasMore: true } })); await page.route('**/api/student/native-forms/results?page=1', route => route.fulfill({ json: { items: [], hasMore: false } })); await page.getByRole('button', { name: 'Meus resultados 3FM' }).click(); await page.getByRole('button', { name: 'Próximos resultados' }).click(); await expect(page.getByText('Página 2', { exact: true })).toBeVisible(); await expect(page.getByRole('button', { name: 'Próximos resultados' })).toBeDisabled(); await page.getByRole('button', { name: 'Resultados anteriores' }).click(); await expect(page.getByText('Página 1', { exact: true })).toBeVisible();
});
