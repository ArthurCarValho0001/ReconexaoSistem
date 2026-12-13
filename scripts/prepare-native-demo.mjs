import { spawnSync } from 'node:child_process';
import { mkdirSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const root = fileURLToPath(new URL('../', import.meta.url));
const docker = process.env.RECONEXAO_DOCKER ?? path.join(process.env.LOCALAPPDATA, 'Programs/DockerDesktop/resources/bin/docker.exe');
function command(executable, args, options = {}) {
  const result = spawnSync(executable, args, { cwd: root, encoding: 'utf8', ...options });
  if (result.status !== 0) throw new Error('Falha no estágio de preparação Dev; detalhes privados suprimidos.');
  return result.stdout;
}
const info = JSON.parse(command(docker, ['inspect', 'reconexao-dev-db-1']))[0];
const binding = info.HostConfig.PortBindings['5432/tcp'];
if (info.Config.Labels['com.docker.compose.project'] !== 'reconexao-dev' || info.State.Health.Status !== 'healthy' || binding.length !== 1 || binding[0].HostIp !== '127.0.0.1' || binding[0].HostPort !== '55432' ||
    !info.Mounts.some(m => m.Type === 'volume' && m.Name === 'reconexao-dev_dev_data' && m.Destination === '/var/lib/postgresql')) throw new Error('Dev local persistente inesperado.');
const read = input => command(docker, ['exec','-i',info.Id,'psql','-XqAt','-v','ON_ERROR_STOP=1','-U','reconexao_dev_owner','-d','reconexao_dev'], { input });
const tables = ['GoogleImportedResponse','GoogleResponseRevision','GoogleActivityCompletion','PointAwards'];
function fingerprint() {
  return tables.map(table => read(`BEGIN READ ONLY; SELECT coalesce(jsonb_agg(to_jsonb(t) - 'NativeSubmissionId' ORDER BY to_jsonb(t)::text),'[]')::text FROM "${table}" t; COMMIT;`)).concat([
    read(`BEGIN READ ONLY; SELECT jsonb_agg(jsonb_build_array("Id","Role","PasswordHash") ORDER BY "Id")::text FROM "AspNetUsers"; COMMIT;`),
    read(`BEGIN READ ONLY; SELECT jsonb_agg(to_jsonb(t) ORDER BY "UserId")::text FROM "GoogleIdentityLink" t; COMMIT;`),
    read(`BEGIN READ ONLY; SELECT jsonb_agg(jsonb_build_array("Id","Subject","Status") ORDER BY "Id")::text FROM "GoogleOwnerAuthorization"; COMMIT;`),
  ]);
}
const before = fingerprint();
const directory = path.join(root, 'local-data/backups'); mkdirSync(directory, { recursive: true });
const backup = path.join(directory, 'dev-before-native-' + Date.now() + '.dump');
const dump = command(docker, ['exec',info.Id,'pg_dump','-U','reconexao_dev_owner','-d','reconexao_dev','-Fc'], { encoding: null, maxBuffer: 64 * 1024 * 1024 });
writeFileSync(backup, dump, { flag: 'wx' });
command(process.execPath, ['scripts/local.mjs','migrate']);
command(process.execPath, ['scripts/local.mjs','auth-demo']);
const after = fingerprint();
if (JSON.stringify(before) !== JSON.stringify(after)) throw new Error('Histórico/contas/vínculos divergiram; preserve backup e investigue antes da demonstração.');
const migrations = read('SELECT count(*) FROM "__EFMigrationsHistory";').trim();
console.log(`PASSOU: backup privado (${dump.length} bytes), Dev com ${migrations} migrations, respostas/revisões/conclusões/pontos/contas/vínculos/autorização preservados. Nenhuma senha redefinida ou direito comercial concedido.`);
console.log('Backup ignorado: ' + path.relative(root, backup));
