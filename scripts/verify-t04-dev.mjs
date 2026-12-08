import { readFileSync } from 'node:fs';
import https from 'node:https';
import assert from 'node:assert/strict';

const data = new URL('../local-data/', import.meta.url);
const ca = readFileSync(new URL('https.pem', data));
const { password } = JSON.parse(readFileSync(new URL('auth-dev.json', data), 'utf8'));
const sessions = [];

function session() {
  const value = { cookies: new Map(), token: null };
  sessions.push(value);
  return value;
}

function request(current, method, route, body) {
  return new Promise((resolve, reject) => {
    const payload = body === undefined ? null : JSON.stringify(body);
    const headers = { Cookie: [...current.cookies].map(([key, value]) => `${key}=${value}`).join('; ') };
    if (payload !== null) {
      headers['Content-Type'] = 'application/json';
      headers['Content-Length'] = Buffer.byteLength(payload);
      headers['X-CSRF-TOKEN'] = current.token;
    }
    const call = https.request({ hostname: 'localhost', port: 5001, path: route, method, ca, headers, timeout: 15000 }, response => {
      for (const cookie of response.headers['set-cookie'] ?? []) {
        const pair = cookie.split(';')[0];
        const separator = pair.indexOf('=');
        current.cookies.set(pair.slice(0, separator), pair.slice(separator + 1));
      }
      let raw = '';
      response.setEncoding('utf8');
      response.on('data', chunk => { raw += chunk; });
      response.on('end', () => {
        try { resolve({ status: response.statusCode, data: raw ? JSON.parse(raw) : null }); }
        catch { reject(new Error('invalid_response')); }
      });
      response.on('error', reject);
    });
    call.on('error', reject);
    call.on('timeout', () => call.destroy(new Error('timeout')));
    if (payload !== null) call.write(payload);
    call.end();
  });
}

async function login(current, email, role) {
  const csrf = await request(current, 'GET', '/api/auth/csrf');
  assert.equal(csrf.status, 200);
  current.token = csrf.data.token;
  assert.equal((await request(current, 'POST', '/api/auth/login', { email, password })).status, 200);
  const renewed = await request(current, 'GET', '/api/auth/csrf');
  assert.equal(renewed.status, 200);
  current.token = renewed.data.token;
  const own = await request(current, 'GET', '/api/auth/session');
  assert.equal(own.status, 200);
  assert.equal(own.data.email, email);
  assert.equal(own.data.role, role);
}

let phase = 'health';
let ownerStatus;
try {
  const anonymous = session();
  assert.equal((await request(anonymous, 'GET', '/health/ready')).status, 200);
  assert.equal((await request(anonymous, 'GET', '/api/student/entry')).status, 401);
  assert.equal((await request(anonymous, 'GET', '/api/admin/google/forms/catalog')).status, 401);

  phase = 'aluno';
  const student = session();
  await login(student, 'aluno.a@example.test', 'aluno');
  const entry = await request(student, 'GET', '/api/student/entry');
  assert.equal(entry.status, 200);
  assert.equal(entry.data.initialCompleted, true);
  assert.equal(entry.data.status, 'completed');
  assert.ok(entry.data.initial);
  assert.equal(entry.data.initial.available, false);
  assert.equal(entry.data.initial.formUrl, null);
  const initialOpen = await request(student, 'GET', `/api/student/forms/${entry.data.initial.registrationId}/open`);
  assert.equal(initialOpen.status, 403);
  assert.equal(initialOpen.data.status, 'activity_completed');
  assert.equal((await request(student, 'GET', '/api/admin/google/forms/catalog')).status, 403);
  assert.equal((await request(student, 'GET', '/api/admin/relatos')).status, 403);
  assert.equal((await request(student, 'GET', '/api/student/help')).status, 200);
  assert.equal((await request(student, 'GET', '/api/student/access')).status, 200);
  const link = await request(student, 'GET', '/api/google/link');
  assert.equal(link.status, 200);
  assert.equal(link.data.linked, true);

  phase = 'acompanhamento';
  assert.ok(entry.data.followUps.length > 0);
  for (const form of entry.data.followUps) {
    const due = Date.parse(form.availableAt);
    assert.ok(Number.isFinite(due));
    const opened = await request(student, 'GET', `/api/student/forms/${form.registrationId}/open`);
    if (form.completed) {
      assert.equal(form.available, false);
      assert.equal(opened.status, 403);
      assert.equal(opened.data.status, 'activity_completed');
    } else if (Date.now() < due) {
      assert.equal(form.available, false);
      assert.equal(form.formUrl, null);
      assert.equal(form.reason, 'followup_not_available');
      assert.equal(opened.status, 403);
      assert.equal(opened.data.status, 'followup_not_available');
    } else {
      assert.equal(form.available, true);
      assert.equal(opened.status, 200);
    }
  }

  phase = 'admin';
  const admin = session();
  await login(admin, 'admin@example.test', 'admin');
  const owner = await request(admin, 'GET', '/api/admin/google/forms/status');
  assert.equal(owner.status, 200);
  assert.ok(['authorized', 'reauthorization_required', 'not_authorized', 'revoked'].includes(owner.data.status));
  ownerStatus = owner.data.status;
  assert.equal((await request(admin, 'GET', '/api/student/entry')).status, 403);
  assert.equal((await request(admin, 'GET', '/api/admin/relatos?limit=1')).status, 200);
  const catalog = await request(admin, 'GET', '/api/admin/google/forms/catalog');
  assert.equal(catalog.status, 200);
  assert.ok(catalog.data.items.some(form => form.kind === 'initial'));
  assert.ok(catalog.data.items.some(form => form.kind === 'followup'));
  for (const form of catalog.data.items) {
    const route = `/api/admin/google/forms/catalog/${form.id}/responses?limit=1`;
    assert.equal((await request(student, 'GET', route)).status, 403);
    assert.equal((await request(anonymous, 'GET', route)).status, 401);
    assert.equal((await request(admin, 'GET', route)).status, 200);
  }
} catch {
  console.error(`FALHOU: verificação T04 dev (${phase}). Confira API Development com Google habilitado, banco dev e contas existentes; detalhes privados suprimidos.`);
  process.exitCode = 1;
} finally {
  for (const current of sessions.filter(value => value.token)) {
    try {
      assert.equal((await request(current, 'POST', '/api/auth/logout', {})).status, 204);
    } catch {
      console.error('FALHOU: encerramento de sessão fictícia; confira a API local.');
      process.exitCode = 1;
    }
  }
}
if (!process.exitCode) {
  console.log('PASSOU: demonstração T04 dev; inicial concluído, acompanhamento conforme calendário, anônimo/aluno/admin e consulta protegida. Sessões encerradas. Nenhum envio ou sync solicitado.');
  console.log(ownerStatus === 'authorized'
    ? 'Google Forms: autorização registrada; disponibilidade externa não testada por este comando.'
    : 'Google Forms: autorização humana necessária; novas importações reais bloqueadas.');
}
