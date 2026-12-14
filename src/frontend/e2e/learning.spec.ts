import { expect, test, type Page, type Route } from '@playwright/test';
import { openFixture } from './fixtureNavigation';

const id = '11111111-1111-4111-8111-111111111111';

const diagnostics = new WeakMap<Page, { errors: string[]; expected: Set<string> }>();
test.beforeEach(async ({ page }) => {
  const errors: string[] = [];
  const expected = new Set<string>();
  diagnostics.set(page, { errors, expected });
  page.on('pageerror', error => errors.push(error.message));
  page.on('requestfailed', request => errors.push('Falha de rede: ' + new URL(request.url()).pathname));
  page.on('console', message => {
    if (message.type() === 'error') errors.push(message.location().url + ' ' + message.text());
  });
});

function expectedRejection(page: Page, route: Route, status: 403 | 409, code: string) {
  const reason = status === 403 ? 'Forbidden' : 'Conflict';
  diagnostics.get(page)!.expected.add(`${route.request().url()} Failed to load resource: the server responded with a status of ${status} (${reason})`);
  return route.fulfill({ status, json: { status: code } });
}

test.afterEach(async ({ page }) => {
  const { errors, expected } = diagnostics.get(page)!;
  expect(errors.filter(error => !expected.has(error))).toEqual([]);
});

async function fixture(page: Page, role: 'admin' | 'aluno', fragment = '') {
  const context = page.context();
  await context.route('**/api/admin/notifications', route => route.fulfill({ json: { adapterAvailable: true, counts: [], retries: [] } }));
  await context.route('**/api/admin/renewal-price', route => route.fulfill({ json: { cents: null } }));
  await context.route('**/api/admin/learning/access/expirations?*', route => route.fulfill({ json: { items: [], hasMore: false } }));
  await context.route('**/api/student/learning/access', route => route.fulfill({ json: {
    activeUntil: null, latestEnd: null, initialCompleted: true, highestLevel: 0, renewalPriceCents: null, warning: null,
  } }));
  await page.route('**/api/foundation', route => route.fulfill({ json: { status: 'ready' } }));
  await page.route('**/api/auth/session', route => route.fulfill({ json: { id, email: role + '@example.test', role } }));
  await page.route('**/api/auth/csrf', route => route.fulfill({ json: { token: 'FICTICIO_TEST_ONLY' } }));
  await page.route('**/api/admin/relatos*', route => route.fulfill({ json: { items: [], nextCursor: null } }));
  await page.route('**/api/student/entry', route => route.fulfill({ json: { initialCompleted: true, status: 'completed', nativeInitial: null } }));
  await page.route('**/api/pontos/meus', route => route.fulfill({ json: { balance: 10, target: 200, recent: [] } }));
  await openFixture(page, fragment);
}

test('ativação remove o código do endereço e exige confirmação da API', async ({ page }) => {
  const code = 'convite-ficticio-de-interface';
  await page.route('**/api/auth/activate', route => {
    expect(route.request().postDataJSON().code).toBe(code);
    expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_TEST_ONLY');
    return route.fulfill({ json: { status: 'activated' } });
  });
  await fixture(page, 'aluno', '#ativar=' + code);
  await expect(page.getByRole('heading', { name: 'Ativar conta' })).toBeVisible();
  expect(new URL(page.url()).hash).toBe('');
  await page.getByLabel('Crie sua senha').fill('Ficticia-Ativacao1!');
  await page.getByRole('button', { name: 'Ativar conta' }).click();
  await expect(page.getByText(/Conta ativada/)).toBeVisible();
});

test('admin seleciona aluno e gerencia vigência com o e-mail selecionado', async ({ page }) => {
  await page.route('**/api/admin/students?*', route => route.fulfill({ json: { hasNext: false, items: [{
    id, email: 'selecionado@example.test', lastLoginAt: null, activeUntil: null, points: 10, initialCompleted: true, classes: ['Turma A'],
  }] } }));
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Alunos', exact: true }).click();
  await expect(page.getByText('Turma A', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Gerenciar acesso' }).click();
  await expect(page.getByLabel('E-mail do aluno', { exact: true })).toHaveValue('selecionado@example.test');
});

test('trocar o aluno limpa a confirmação de acesso do aluno anterior', async ({ page }) => {
  await page.route('**/api/admin/learning/access/manual', route => route.fulfill({ json: { id } }));
  await page.route('**/api/admin/learning/access?email=*', route => route.fulfill({ json: [] }));
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Acesso', exact: true }).click();
  const email = page.getByLabel('E-mail do aluno', { exact: true });
  await email.fill('primeiro@example.test');
  await page.getByLabel('Motivo da concessão manual').fill('Demonstração fictícia');
  await page.getByRole('button', { name: 'Conceder acesso' }).click();
  await expect(page.getByText('Acesso concedido.', { exact: true })).toBeVisible();
  await expect(email).toBeEnabled();
  await email.fill('segundo@example.test');
  await expect(page.getByText('Acesso concedido.', { exact: true })).toHaveCount(0);
});

const nativeForm = (kind = 'common') => ({ id, activityId: 'pratica-1', kind, version: 2, revision: 3, status: 'published', lessonId: null, moduleId: null, attemptRevision: 0, answers: {}, content: { title: 'Exercício nativo fictício', description: '', synthetic: true, dimensions: [], feedbacks: [], questions: [{ id: 'q1', title: 'Questão fictícia', type: 'short', required: true, options: [], weight: 1, reverse: false }] } });

test('aluno abre exercício nativo no módulo por meio da autorização da API', async ({ page }) => {
  let reads = 0;
  await page.route('**/api/student/catalog', route => route.fulfill({ json: { modules: [{ id, level: 1, title: 'Módulo fictício', description: '', position: 0, published: true }], lessons: [], materials: [], nativeExercises: [{ id, activityId: 'Prática', moduleId: id, lessonId: null, completed: false }] } }));
  await page.route('**/api/student/native-forms/' + id, route => { reads++; return route.fulfill({ json: nativeForm() }); });
  await fixture(page, 'aluno');
  await page.getByRole('button', { name: 'Conteúdos', exact: true }).click();
  await page.getByRole('button', { name: 'Responder exercício no Reconexão' }).click();
  await expect(page.getByRole('heading', { name: 'Exercício nativo fictício' })).toBeVisible();
  expect(reads).toBe(1); await expect(page.getByRole('textbox')).toHaveCount(1);
});

test('admin cadastra as cinco perguntas nativas do Day para a data de Brasília', async ({ page }) => {
  let payload: { kind?: string; dayDate?: string; content?: { questions: unknown[] } } | undefined;
  await page.route('**/api/admin/catalog', route => route.fulfill({ json: { modules: [], lessons: [] } }));
  await page.route('**/api/admin/native-forms', route => {
    if (route.request().method() !== 'POST') return route.fulfill({ json: { items: [] } });
    payload = route.request().postDataJSON();
    return route.fulfill({ status: 201, json: { ...nativeForm('day'), ...payload, status: 'draft', revision: 1 } });
  });
  await fixture(page, 'admin'); await page.getByRole('button', { name: 'Formulários', exact: true }).click();
  await page.getByRole('button', { name: 'Criar formulário' }).click();
  await page.getByRole('combobox', { name: 'Categoria', exact: true }).selectOption('day');
  await page.getByLabel('Data do Day em Brasília').fill('2026-12-10');
  await page.getByLabel('Identificador da atividade', { exact: true }).fill('day-dezembro');
  await page.getByLabel('Título', { exact: true }).fill('Day fictício');
  for(let i=0;i<5;i++){await page.getByRole('button', { name: 'Adicionar pergunta', exact: true }).click();await page.getByRole('textbox', { name: 'Enunciado', exact: true }).nth(i).fill('Pergunta fictícia '+(i+1));}
  await page.getByRole('button', { name: 'Salvar rascunho', exact: true }).click();
  await expect(page.getByText('Rascunho salvo.', { exact: true })).toBeVisible();
  expect(payload).toMatchObject({ kind: 'day', dayDate: '2026-12-10' });expect(payload!.content!.questions).toHaveLength(5);
});

test('admin prepara nova versão nativa mantendo a aula e a atividade lógica', async ({ page }) => {
  const lessonId = '22222222-2222-4222-8222-222222222222';
  const form = { ...nativeForm(), lessonId };
  await page.route('**/api/admin/native-forms', route => route.fulfill({ json: { items: [form] } }));
  await page.route('**/api/admin/native-forms/' + id, route => route.fulfill({ json: form }));
  await page.route('**/api/admin/native-forms/' + id + '/new-version', route => {expect(route.request().postDataJSON()).toEqual({ revision: 3 });return route.fulfill({ json: { ...form, status: 'draft', revision: 1, version: 3 } });});
  await page.route('**/api/admin/catalog', route => route.fulfill({ json: { modules: [{ id, title: 'Curso', level: 1 }], lessons: [{ id: lessonId, moduleId: id, title: 'Aula A', archived: false }] } }));
  await fixture(page, 'admin'); await page.getByRole('button', { name: 'Formulários', exact: true }).click();
  await page.getByRole('button', { name: 'Gerenciar formulário' }).click();
  await page.getByRole('button', { name: 'Criar nova versão' }).click();
  await expect(page.getByLabel('Identificador da atividade', { exact: true })).toHaveValue('pratica-1');
  await expect(page.getByText(/Versão 3 · Rascunho/)).toBeVisible();
  await expect(page.getByLabel('Aula do exercício (opcional)')).toHaveValue(lessonId);
});

test('admin envia PDF em rascunho antes da publicação', async ({ page }) => {
  await page.route('**/api/admin/catalog', route => route.fulfill({ json: { materialUploadEnabled: true,
    modules: [{ id, level: 1, title: 'Curso', published: true }], lessons: [], materials: [{ id, moduleId: id, title: 'Leitura', published: false }],
  } }));
  await page.route('**/api/admin/catalog/materials/*/file', route => {
    expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_TEST_ONLY');
    expect(route.request().headers()['content-type']).toBe('application/pdf');
    return route.fulfill({ json: { saved: true } });
  });
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Conteúdos', exact: true }).click();
  await page.getByLabel('Arquivo PDF').setInputFiles({ name: 'fixture.pdf', mimeType: 'application/pdf', buffer: Buffer.from('%PDF-1.4\n%%EOF') });
  await page.getByRole('button', { name: 'Enviar PDF' }).click();
  await expect(page.getByText(/PDF salvo/)).toBeVisible();
});

test('admin reprocessa notificações pendentes e consulta a fila atualizada', async ({ page }) => {
  let processed = false;
  await page.route('**/api/admin/notifications', route => route.fulfill({ json: { adapterAvailable: true,
    counts: [{ status: processed ? 'captured_local' : 'retry', count: 1 }],
    retries: processed ? [] : [{ id, kind: 'expired', attempts: 2, nextAttemptAt: '2026-12-07T12:00:00Z' }],
  } }));
  await page.route('**/api/admin/notifications/retry', route => {
    processed = true;
    expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_TEST_ONLY');
    return route.fulfill({ json: { processed: 1 } });
  });
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Acesso', exact: true }).click();
  await page.getByText('Próximas tentativas de entrega (até 20)').click();
  await expect(page.getByText(/Aviso de vencimento · Tentativas realizadas: 2/)).toBeVisible();
  await expect(page.locator('time[datetime="2026-12-07T12:00:00Z"]')).toContainText('09:00:00');
  await page.getByRole('button', { name: 'Repetir tentativas pendentes' }).click();
  await expect(page.getByText('Próximas tentativas de entrega (até 20)')).toHaveCount(0);
  await expect(page.getByText('Capturados em simulação local: 1')).toBeVisible();
});

test('admin ajusta a janela da gravação sem cadastrar outro vídeo', async ({ page }) => {
  const start = '2026-12-01T12:00:00.000Z', end = '2026-12-10T12:00:00.000Z';
  await page.route('**/api/admin/events', route => route.fulfill({ json: {
    meetings: [{ id, title: 'Reunião fictícia', startsAt: start, opensAt: start, closesAt: end, published: true }],
    notices: [], classes: [], videos: [{ id, meetingId: id, availableFrom: start, availableUntil: end }], localVideoEnabled: true,
  } }));
  let submitted: unknown;
  await page.route('**/api/admin/videos/*/availability', route => {
    expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_TEST_ONLY');
    submitted = route.request().postDataJSON();
    return route.fulfill({ json: submitted });
  });
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Reuniões e avisos' }).click();
  await page.getByRole('button', { name: 'Editar disponibilidade da gravação' }).click();
  await page.getByLabel('Fim da exibição').fill('');
  await page.getByRole('button', { name: 'Salvar disponibilidade' }).click();
  await expect.poll(() => submitted).toEqual({ availableFrom: start, availableUntil: null });
  const bytes = Buffer.from('000000106674797069736f6d00000000', 'hex');
  await page.route('**/api/admin/videos/*/file', route => {
    expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_TEST_ONLY');
    expect(route.request().headers()['content-type']).toBe('video/mp4');
    expect(route.request().postDataBuffer()).toEqual(bytes);
    return route.fulfill({ status: 204 });
  });
  await page.getByLabel('Arquivo MP4').setInputFiles({ name: 'fixture.mp4', mimeType: 'video/mp4', buffer: bytes });
  await page.getByRole('button', { name: 'Enviar MP4' }).click();
  await expect(page.getByText('MP4 salvo no armazenamento privado.')).toBeVisible();
});

test('aluno abre a comunidade e recebe orientação quando o acesso venceu', async ({ page }) => {
  await page.route('**/api/student/community/open', route => expectedRejection(page, route, 403, 'access_required'));
  await fixture(page, 'aluno');
  await page.getByRole('button', { name: 'Comunidade' }).click();
  await page.getByRole('button', { name: 'Abrir grupo no WhatsApp' }).click();
  await expect(page.getByRole('status')).toContainText('regularizado');
});

test('admin salva convite e aluno abre o destino cadastrado', async ({ page }) => {
  const inviteUrl = 'https://chat.whatsapp.com/Ficticio';
  let saved: string | null = null;
  await page.route('**/api/admin/community', route => {
    if (route.request().method() === 'POST') saved = route.request().postDataJSON().inviteUrl;
    return route.fulfill({ json: { inviteUrl: saved } });
  });
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Comunidade' }).click();
  await page.getByLabel('Convite do grupo no WhatsApp').fill(inviteUrl);
  await page.getByRole('button', { name: 'Salvar convite' }).click();
  await expect.poll(() => saved).toBe(inviteUrl);
  await page.route('**/api/student/community/open', route => {
    expect(route.request().method()).toBe('POST');
    expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_TEST_ONLY');
    return route.fulfill({ json: { inviteUrl: saved } });
  });
  await page.route(inviteUrl, route => route.fulfill({ contentType: 'text/html; charset=utf-8', body: '<h1>Grupo fictício</h1>' }));
  await fixture(page, 'aluno');
  await page.getByRole('button', { name: 'Comunidade' }).click();
  await page.getByRole('button', { name: 'Abrir grupo no WhatsApp' }).click();
  await expect(page).toHaveURL(inviteUrl);
  await expect(page.getByRole('heading', { name: 'Grupo fictício' })).toBeVisible();
});

test('indicadores distinguem último login antigo de data desconhecida', async ({ page }) => {
  await page.route('**/api/admin/dashboard', route => route.fulfill({ json: {
    students: 5, initialCompleted: 1, pointsTargetReached: 0, lastLoginAtLeast30DaysAgo: 2, unknownLastLogin: 1,
  } }));
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Indicadores' }).click();
  await expect(page.getByLabel('Último login há pelo menos 30 dias')).toHaveAttribute('value', '2');
  await expect(page.getByText('Alunos sem data de login registrada: 1.')).toBeVisible();
});

test('admin consulta vencimentos e navega entre páginas', async ({ page }) => {
  await page.route('**/api/admin/renewal-price', route => route.fulfill({ json: { cents: null } }));
  await page.route('**/api/admin/learning/access/expirations?*', route => {
    const first = new URL(route.request().url()).searchParams.get('page') === '1';
    return route.fulfill({ json: { items: [{ email: first ? 'vigente@example.test' : 'vencido@example.test',
      endsAt: '2026-12-06T15:00:00Z', expired: !first }], hasMore: first } });
  });
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Acesso', exact: true }).click();
  await expect(page.getByText('vigente@example.test')).toBeVisible();
  await page.getByRole('button', { name: 'Próxima página' }).click();
  await expect(page.getByText('vencido@example.test')).toBeVisible();
  await page.getByRole('button', { name: 'Página anterior' }).click();
  await expect(page.getByText('vigente@example.test')).toBeVisible();
});

test('admin cadastra módulo com token CSRF e confirma que aparece como rascunho', async ({ page }) => {
  let module: Record<string, unknown> | undefined;
  await page.route('**/api/admin/catalog', route => route.fulfill({ json: { modules: module ? [module] : [], lessons: [], materials: [] } }));
  await page.route('**/api/admin/catalog/modules', route => {
    expect(route.request().headers()['x-csrf-token']).toBe('FICTICIO_TEST_ONLY');
    module = { ...route.request().postDataJSON(), id };
    return route.fulfill({ json: { id } });
  });
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Conteúdos', exact: true }).click();
  await page.getByRole('button', { name: 'Novo módulo' }).click();
  await page.getByLabel('Título').fill('Módulo fictício');
  await page.getByLabel('Nível').selectOption('2');
  await page.getByRole('button', { name: 'Salvar', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Módulo fictício' })).toBeVisible();
  await expect(page.getByText('Reconexão II · Rascunho')).toBeVisible();
  expect(module).toMatchObject({ title: 'Módulo fictício', level: 2, position: 0, published: false });
});

test('admin vê conflito de última vaga e continua com os dados da turma', async ({ page }) => {
  await page.route('**/api/admin/classes', route => route.fulfill({ json: [{ id, name: 'Turma fictícia', capacity: 1, enrolled: 1 }] }));
  await page.route(`**/api/admin/classes/${id}/allocate`, route => expectedRejection(page, route, 409, 'class_full'));
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Turmas', exact: true }).click();
  await page.getByRole('button', { name: 'Alocar aluno' }).click();
  await page.getByLabel('E-mail do aluno').fill('aluno.a@example.test');
  await page.getByRole('button', { name: 'Salvar', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('limite de vagas');
  await expect(page.getByText('1 de 1 vagas ocupadas')).toBeVisible();
  await expect(page.getByLabel('E-mail do aluno')).toHaveValue('aluno.a@example.test');
});

test('aluno vê bloqueio comercial e encontra regularização sem menu de ranking', async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 800 });
  await page.route('**/api/student/catalog', route => expectedRejection(page, route, 403, 'access_required'));
  await page.route('**/api/student/learning/access', route => route.fulfill({ json: {
    activeUntil: null, latestEnd: '2026-12-04T15:00:00Z', initialCompleted: true, highestLevel: 0,
    renewalPriceCents: 8990, warning: 'expired',
  } }));
  await fixture(page, 'aluno');
  await expect(page.getByRole('button', { name: 'Ranking', exact: true })).toHaveCount(0);
  await expect(page.getByRole('heading', { name: 'Seu acesso venceu' })).toBeVisible();
  await page.getByRole('button', { name: 'Consultar renovação' }).click();
  await expect(page.getByRole('heading', { name: 'Vigência' })).toBeVisible();
  await page.getByRole('button', { name: 'Conteúdos', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('regularizado');
  await page.getByRole('button', { name: 'Acesso', exact: true }).click();
  await expect(page.getByText(/Valor atual da renovação: R\$\s*89,90/)).toBeVisible();
  expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(360);
});

test('reunião solicita link à API somente ao clicar e abre o destino aprovado', async ({ page }) => {
  const url = 'https://meet.google.com/ficticio';
  await page.route('**/api/student/events', route => route.fulfill({ json: { meetings: [{
    id, title: 'Encontro fictício', description: '', startsAt: '2026-12-04T15:00:00Z',
    canJoin: true, cancelled: false, mediation: true,
  }], notices: [] } }));
  let clicks = 0;
  await page.route(`**/api/student/events/meetings/${id}/join`, route => {
    clicks++;
    expect(route.request().method()).toBe('POST');
    return route.fulfill({ json: { joinUrl: url } });
  });
  await page.route(url, route => route.fulfill({ contentType: 'text/html', body: '<h1>Destino de teste</h1>' }));
  await fixture(page, 'aluno');
  await page.getByRole('button', { name: 'Reuniões e avisos' }).click();
  await expect(page.getByRole('button', { name: 'Abrir reunião' })).toBeVisible();
  expect(clicks).toBe(0);
  await page.getByRole('button', { name: 'Abrir reunião' }).click();
  await expect(page.getByRole('heading', { name: 'Destino de teste' })).toBeVisible();
  expect(clicks).toBe(1);
});
test('preço de renovação preserva os centavos do campo até a consulta', async ({ page }) => {
  let cents = Number.MAX_SAFE_INTEGER;
  await page.route('**/api/admin/renewal-price', route => {
    if (route.request().method() === 'POST') cents = route.request().postDataJSON().cents;
    return route.fulfill({ json: { cents } });
  });
  await fixture(page, 'admin');
  await page.getByRole('button', { name: 'Acesso', exact: true }).click();
  await expect(page.getByText(/Valor atual: R\$\s*90\.071\.992\.547\.409,91/)).toBeVisible();
  await page.getByLabel('Novo valor em reais').fill('90071992547409,90');
  await page.getByRole('button', { name: 'Salvar preço' }).click();
  await expect(page.getByText('Preço de renovação salvo.')).toBeVisible();
  expect(cents).toBe(9007199254740990);
  await expect(page.getByText(/Valor atual: R\$\s*90\.071\.992\.547\.409,90/)).toBeVisible();
  await page.getByLabel('Novo valor em reais').fill('1.234,56');
  await page.getByRole('button', { name: 'Salvar preço' }).click();
  await expect(page.getByText(/Valor atual: R\$\s*1\.234,56/)).toBeVisible();
  expect(cents).toBe(123456);
  await page.getByLabel('Novo valor em reais').fill('1.234');
  await page.getByRole('button', { name: 'Salvar preço' }).click();
  await expect(page.getByRole('alert')).toContainText('até duas casas decimais');
  expect(cents).toBe(123456);
});
