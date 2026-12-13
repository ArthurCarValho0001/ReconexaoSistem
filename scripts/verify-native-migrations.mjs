import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { randomUUID } from 'node:crypto';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// Ensaio apenas no cluster Test tmpfs. Nunca aponta para o Dev.
const root = fileURLToPath(new URL('../', import.meta.url));
const docker = process.env.RECONEXAO_DOCKER ?? path.join(process.env.LOCALAPPDATA, 'Programs/DockerDesktop/resources/bin/docker.exe');
const container = 'reconexao-test-db-1';
const owner = 'reconexao_test_owner';
const app = 'reconexao_test_app';
function run(executable, args, options = {}) {
  const result = spawnSync(executable, args, { cwd: root, encoding: 'utf8', ...options });
  if (result.status !== 0) throw new Error('Falha no ensaio: ' + (executable === docker ? args[0] : executable));
  return result.stdout.trim();
}
const info = JSON.parse(run(docker, ['inspect', container]))[0];
if (info.Config.Labels['com.docker.compose.project'] !== 'reconexao-test' || info.State.Health.Status !== 'healthy' ||
    info.Mounts.some(m => m.Type === 'volume') ||
    !(Object.hasOwn(info.HostConfig.Tmpfs ?? {}, '/var/lib/postgresql') || info.Mounts.some(m => m.Type === 'tmpfs' && m.Destination === '/var/lib/postgresql')))
  throw new Error('Recusado: exige Test saudável e descartável.');
const config = JSON.parse(readFileSync(path.join(root, 'local-data/test.json'), 'utf8'));
const fields = new Map();
for (const segment of config.connection.split(';').filter(Boolean)) {
  const separator = segment.indexOf('=');
  const key = segment.slice(0, separator).trim().toLowerCase();
  if (separator < 1 || fields.has(key)) throw new Error('Configuração Test ambígua.');
  fields.set(key, segment.slice(separator + 1).trim());
}
if (fields.get('host') !== '127.0.0.1' || fields.get('port') !== '55433' || fields.get('database') !== 'reconexao_test' || fields.get('username') !== app ||
    [...fields.keys()].some(key => !['host','port','database','username','password','timeout','command timeout','include error detail'].includes(key)))
  throw new Error('Configuração Test inesperada.');
const sql = (database, input) => run(docker, ['exec', '-i', container, 'psql', '-X', '-qAt', '-v', 'ON_ERROR_STOP=1', '-U', owner, '-d', database], { input });
function migrate(database, target) {
  const args = ['ef', 'database', 'update'];
  if (target) args.push(target);
  args.push('--no-build', '--project', 'src/backend/Reconexao.Api');
  run('dotnet', args, { env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Test', ConnectionStrings__Database: config.connection.replace('Database=reconexao_test;', `Database=${database};`), Auth__KeysPath: path.join(root, 'local-data/keys-migration'), Google__Enabled: 'false' } });
}
const legacyTables = ['AspNetUsers', 'GoogleActivityDefinition', 'GoogleFormRegistration', 'GoogleImportedResponse', 'GoogleResponseRevision', 'GoogleActivityCompletion', 'PointAwards'];
const fingerprint = database => legacyTables.map(table => sql(database, `SELECT coalesce(jsonb_agg(to_jsonb(t) ORDER BY to_jsonb(t)::text),'[]')::text FROM "${table}" t;`));
const seed = `
INSERT INTO "AspNetUsers" ("Id","UserName","NormalizedUserName","Email","NormalizedEmail","EmailConfirmed","PhoneNumberConfirmed","TwoFactorEnabled","LockoutEnabled","AccessFailedCount","Role") VALUES
('native-migration-admin','migration-admin@example.test','MIGRATION-ADMIN@EXAMPLE.TEST','migration-admin@example.test','MIGRATION-ADMIN@EXAMPLE.TEST',false,false,false,false,0,'admin'),
('native-migration-student','migration-student@example.test','MIGRATION-STUDENT@EXAMPLE.TEST','migration-student@example.test','MIGRATION-STUDENT@EXAMPLE.TEST',false,false,false,false,0,'aluno');
INSERT INTO "GoogleActivityDefinition" ("ActivityId","Kind") VALUES ('native-migration-legacy','common');
INSERT INTO "GoogleFormRegistration" ("Id","FormId","ActivityId","Version","Kind","Snapshot","SnapshotHash","Status","RegisteredBy","RegisteredAt","NextSyncAt")
VALUES ('a0000000-0000-0000-0000-000000000001','FICTICIO_MIGRATION','native-migration-legacy',1,'common','{}','FICTICIO_HASH','active','native-migration-admin','2026-12-01T12:00:00Z','2099-01-01T00:00:00Z');
INSERT INTO "GoogleImportedResponse" ("Id","RegistrationId","ResponseId","ContentHash","ProtectedResponse","AssociatedUserId","State","CreatedAt","SubmittedAt","ReceivedAt","ProcessedAt")
VALUES (900001,'a0000000-0000-0000-0000-000000000001','FICTICIO_RESPONSE','FICTICIO_HASH','FICTICIO_CIPHER_NAO_OFICIAL','native-migration-student','associated','2026-12-01T12:00:00Z','2026-12-01T12:00:00Z','2026-12-01T12:00:00Z','2026-12-01T12:00:00Z');
INSERT INTO "GoogleResponseRevision" ("Id","ResponseId","ContentHash","ProtectedResponse","SubmittedAt","ObservedAt") VALUES (900001,900001,'FICTICIO_HASH','FICTICIO_CIPHER_NAO_OFICIAL','2026-12-01T12:00:00Z','2026-12-01T12:00:00Z');
INSERT INTO "GoogleActivityCompletion" ("Id","UserId","ActivityId","Kind","RegistrationId","RevisionId","SubmittedAt","AcceptedAt") VALUES (900001,'native-migration-student','native-migration-legacy','common','a0000000-0000-0000-0000-000000000001',900001,'2026-12-01T12:00:00Z','2026-12-01T12:00:00Z');
INSERT INTO "PointAwards" ("UserId","Kind","EventKey","CompletionId","Points","GrantedAt") VALUES ('native-migration-student','common','native-migration-legacy',900001,10,'2026-12-01T12:00:00Z');
`;
for (const mode of ['clean', 'upgrade']) {
  const database = `reconexao_native_${mode}_${randomUUID().replaceAll('-', '')}`;
  if (!/^reconexao_native_(clean|upgrade)_[a-f0-9]{32}$/.test(database)) throw new Error('Nome inesperado.');
  let created = false;
  try {
    sql('reconexao_test', `CREATE DATABASE "${database}" OWNER ${app} TEMPLATE template0;`);
    created = true;
    if (mode === 'upgrade') {
      migrate(database, '20261208220000_PointAwardOwner');
      sql(database, seed);
      const before = fingerprint(database);
      migrate(database);
      // New nullable source columns are additive; compare the original columns explicitly.
      const after = fingerprint(database);
      const completionIndex = legacyTables.indexOf('GoogleActivityCompletion');
      after[completionIndex] = JSON.stringify(JSON.parse(after[completionIndex]).map(row => {
        for (const key of Object.keys(row)) if (!(key in JSON.parse(before[completionIndex])[0])) delete row[key];
        return row;
      }));
      if (before.some((value, index) => JSON.stringify(JSON.parse(value)) !== JSON.stringify(JSON.parse(after[index]))))
        throw new Error('Histórico sintético mudou na migração.');
    } else migrate(database);
    const count = sql(database, 'SELECT count(*) FROM "__EFMigrationsHistory";');
    console.log(`PASSOU: ${mode}, ${count} migrations; histórico representativo preservado quando aplicável.`);
  } finally {
    if (created) sql('reconexao_test', `DROP DATABASE "${database}";`);
  }
}
