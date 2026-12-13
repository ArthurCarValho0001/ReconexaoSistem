import { spawn, spawnSync } from 'node:child_process';
import { readFileSync, mkdirSync, openSync, closeSync, cpSync } from 'node:fs';
import { randomUUID } from 'node:crypto';
import https from 'node:https';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../', import.meta.url));
const docker = process.env.RECONEXAO_DOCKER ?? path.join(process.env.LOCALAPPDATA, 'Programs/DockerDesktop/resources/bin/docker.exe');
function run(executable, args, options = {}) {
  const result = spawnSync(executable, args, { cwd: root, encoding: 'utf8', ...options });
  if (result.status !== 0) throw new Error('Falha no estágio ' + (executable === docker ? args[0] : path.basename(executable)));
  return result.stdout?.trim();
}
const container = 'reconexao-test-db-1';
const info = JSON.parse(run(docker, ['inspect', container]))[0];
if (info.Config.Labels['com.docker.compose.project'] !== 'reconexao-test' || info.State.Health.Status !== 'healthy' || info.Mounts.some(m => m.Type === 'volume') ||
    !(Object.hasOwn(info.HostConfig.Tmpfs ?? {}, '/var/lib/postgresql') || info.Mounts.some(m => m.Type === 'tmpfs' && m.Destination === '/var/lib/postgresql')))
  throw new Error('Exige cluster Test saudável e descartável.');
const config = JSON.parse(readFileSync(path.join(root, 'local-data/test.json'), 'utf8'));
const fields = new Map();
for (const segment of config.connection.split(';').filter(Boolean)) {
  const i = segment.indexOf('='); const key = segment.slice(0, i).trim().toLowerCase();
  if (i < 1 || fields.has(key)) throw new Error('Configuração ambígua.'); fields.set(key, segment.slice(i + 1).trim());
}
if (fields.get('host') !== '127.0.0.1' || fields.get('port') !== '55433' || fields.get('database') !== 'reconexao_test' || fields.get('username') !== 'reconexao_test_app' ||
    [...fields.keys()].some(k => !['host','port','database','username','password','timeout','command timeout','include error detail'].includes(k))) throw new Error('Destino Test inválido.');
const database = 'reconexao_native_e2e_' + randomUUID().replaceAll('-', '');
const sql = input => run(docker, ['exec', '-i', container, 'psql', '-XqAt', '-v', 'ON_ERROR_STOP=1', '-U', 'reconexao_test_owner', '-d', 'reconexao_test'], { input });
const data = path.join(root, 'local-data/native-e2e'); mkdirSync(data, { recursive: true });
const apiUrl = 'https://localhost:5011';
const env = { ...process.env, ASPNETCORE_ENVIRONMENT: 'Test', ConnectionStrings__Database: config.connection.replace('Database=reconexao_test;', `Database=${database};`),
  Auth__KeysPath: path.join(data, database), Auth__EmailAdapter: 'Local', Auth__LocalEmailPath: path.join(data, 'email'), Google__Enabled: 'false', NativeForms__AllowSyntheticPublication: 'true',
  ASPNETCORE_URLS: apiUrl, ASPNETCORE_Kestrel__Certificates__Default__Path: path.join(root, 'local-data/https.pem'), ASPNETCORE_Kestrel__Certificates__Default__KeyPath: path.join(root, 'local-data/https.key') };
const ca = readFileSync(env.ASPNETCORE_Kestrel__Certificates__Default__Path);
function ready() { return new Promise(resolve => { const req = https.get(apiUrl + '/health/ready', { ca, timeout: 1000 }, response => { response.resume(); resolve(response.statusCode === 200); }); req.on('error', () => resolve(false)); req.on('timeout', () => req.destroy()); }); }
let api, created = false; const output = openSync(path.join(data, 'api.log'), 'a');
try {
  if (await ready()) throw new Error('Porta 5011 ocupada. Encerre somente a API desta branch antes do ensaio.');
  sql(`CREATE DATABASE "${database}" OWNER reconexao_test_app TEMPLATE template0;`); created = true;
  run('dotnet', ['ef','database','update','--no-build','--project','src/backend/Reconexao.Api'], { env });
  run('dotnet', ['run','--no-build','--no-launch-profile','--project','src/backend/Reconexao.Api','--','--seed-local-auth'], { env: { ...env, LocalAuth__Password: JSON.parse(readFileSync(path.join(root,'local-data/auth-test.json'),'utf8')).password } });
  api = spawn('dotnet', ['run','--no-build','--no-launch-profile','--project','src/backend/Reconexao.Api'], { cwd: root, env, windowsHide: true, stdio: ['ignore',output,output] });
  for (let i = 0; i < 40 && !await ready(); i++) await new Promise(resolve => setTimeout(resolve, 250));
  if (!await ready()) throw new Error('API isolada não iniciou. Consulte o log privado local.');
  console.log('API e PostgreSQL reais: banco temporário nativo limpo, sem alterar o Test compartilhado ou Dev.');
  const e2e = spawnSync(process.env.ComSpec ?? 'cmd.exe', ['/d','/s','/c','npm.cmd --prefix src/frontend run test:e2e -- --config playwright.native-real.config.ts'], { cwd: root, env: { ...process.env, RECONEXAO_NATIVE_URL: 'https://localhost:5183' }, stdio: 'inherit', windowsHide: true });
  process.exitCode = e2e.status ?? 1;
  const artifacts = path.join(data, 'artifacts-' + Date.now());
  cpSync(path.join(root, 'src/frontend/test-results'), artifacts, { recursive: true });
  console.log('Capturas locais preservadas em ' + path.relative(root, artifacts));
} finally {
  if (api && api.exitCode === null) {
    if (process.platform === 'win32') spawnSync('taskkill.exe', ['/PID', String(api.pid), '/T', '/F'], { windowsHide: true, stdio: 'ignore' });
    else api.kill('SIGTERM');
  }
  closeSync(output);
  if (created && /^reconexao_native_e2e_[a-f0-9]{32}$/.test(database)) sql(`DROP DATABASE "${database}" WITH (FORCE);`);
}
