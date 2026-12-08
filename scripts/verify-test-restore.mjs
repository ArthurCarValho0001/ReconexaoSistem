import { spawnSync } from 'node:child_process';
import { randomUUID } from 'node:crypto';

const testDatabase = 'reconexao_test';
const testOwner = 'reconexao_test_owner';
const socket = '/var/run/postgresql';
const postgresData = '/var/lib/postgresql';
const fingerprintSql = String.raw`
BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY;
SELECT format(
    'SELECT jsonb_build_array(%L, count(*), encode(sha256(convert_to(coalesce(string_agg(row_hash, '''' ORDER BY row_hash COLLATE "C"), ''''), ''UTF8'')), ''hex'')) FROM (SELECT encode(sha256(convert_to(to_jsonb(r)::text, ''UTF8'')), ''hex'') AS row_hash FROM %I.%I AS r) AS row_hashes',
    tablename, schemaname, tablename
)
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY tablename COLLATE "C"
\gexec
SELECT format(
    'SELECT jsonb_build_array(%L, last_value::text, is_called, %L) FROM %I.%I',
    'sequence:' || sequencename,
    jsonb_build_array(start_value::text, min_value::text, max_value::text, increment_by::text, cycle, cache_size::text)::text,
    schemaname, sequencename
)
FROM pg_sequences
WHERE schemaname = 'public'
ORDER BY sequencename COLLATE "C"
\gexec
COMMIT;
`;

export function verifyTestRestore(docker) {
  function command(args, { stage = args[0], ...options } = {}) {
    const result = spawnSync(docker, args, { encoding: 'utf8', ...options });
    if (result.status !== 0) throw new Error(`Falha em ${stage}.`);
    return result.stdout?.trim();
  }

  const container = JSON.parse(command(['inspect', '--type', 'container',
    '--format', '[{{json .Id}},{{json .State}},{{json .Config.Labels}},{{json .Mounts}},{{json .HostConfig.Tmpfs}}]',
    'reconexao-test-db-1']));
  const [containerId, state, labels, mounts, tmpfs] = container;
  if (state.Health?.Status !== 'healthy' || labels['com.docker.compose.project'] !== 'reconexao-test' ||
      labels['com.docker.compose.service'] !== 'db' ||
      !(Object.hasOwn(tmpfs ?? {}, postgresData) ||
        mounts.some(mount => mount.Type === 'tmpfs' && mount.Destination === postgresData)) ||
      mounts.some(mount => mount.Type === 'volume' ||
        mount.Destination === postgresData && mount.Type !== 'tmpfs')) {
    throw new Error('A restauração exige o contêiner saudável e descartável do Test.');
  }

  const exec = (args, options) => command(['exec', '-i', containerId, ...args], options);
  const connection = ['--host', socket, '--username', testOwner, '--no-password'];
  const restoreDatabase = `reconexao_restore_${randomUUID().replaceAll('-', '')}`;
  function fingerprint(database) {
    const result = exec(['psql', ...connection, '--dbname', database, '--no-psqlrc',
      '--quiet', '--tuples-only', '--no-align', '--set', 'ON_ERROR_STOP=1'], {
      input: fingerprintSql, stage: 'comparação de dados',
    });
    return result.split('\n').filter(Boolean).map(line => JSON.parse(line));
  }

  const original = fingerprint(testDatabase);
  if (!original.some(([table, count]) => table === '__EFMigrationsHistory' && count > 0) ||
      !original.some(([table, count]) => table === 'FoundationMarkers' && count > 0)) {
    throw new Error('Aplique as migrações no Test antes da restauração.');
  }

  const archive = exec(['mktemp', `${postgresData}/reconexao-test-restore.XXXXXXXXXX`], {
    stage: 'criação do arquivo no tmpfs',
  });
  if (!/^\/var\/lib\/postgresql\/reconexao-test-restore\.[a-zA-Z0-9]{10}$/.test(archive)) {
    throw new Error('Caminho inesperado para o arquivo temporário.');
  }
  let created = false;
  try {
    exec(['pg_dump', ...connection, '--format=custom', '--dbname', testDatabase, '--file', archive],
      { stage: 'pg_dump' });
    exec(['createdb', ...connection, '--template=template0', restoreDatabase], { stage: 'criação do banco temporário' });
    created = true;
    exec(['pg_restore', ...connection, '--single-transaction', '--exit-on-error', '--dbname', restoreDatabase, archive],
      { stage: 'pg_restore' });
    const restored = fingerprint(restoreDatabase);
    if (JSON.stringify(original) !== JSON.stringify(restored)) {
      throw new Error('O conteúdo restaurado divergiu do banco Test de origem.');
    }
  } finally {
    try {
      if (created) exec(['dropdb', ...connection, restoreDatabase], { stage: 'remoção do banco temporário' });
    } finally {
      exec(['rm', '--', archive], { stage: 'remoção do arquivo temporário' });
    }
  }
  const sequences = original.filter(([name]) => name.startsWith('sequence:')).length;
  console.log(`PASSOU: pg_dump e pg_restore no Test isolado, com ${original.length - sequences} tabelas e ${sequences} sequências conferidas.`);
}
