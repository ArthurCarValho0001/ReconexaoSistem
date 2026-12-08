import { spawnSync } from 'node:child_process';
import { randomUUID, createHash } from 'node:crypto';
import { realpathSync, existsSync, mkdirSync, lstatSync, readFileSync } from 'node:fs';
import path from 'node:path';
import net from 'node:net';
import { googleEnvironment } from './google-local.mjs';

async function requireApiStopped() {
  for (const host of ['127.0.0.1', '::1']) {
    const listening = await new Promise((resolve, reject) => {
      const socket = net.createConnection({ host, port: 5001 });
      socket.once('connect', () => { socket.destroy(); resolve(true); });
      socket.once('error', error => error.code === 'ECONNREFUSED' ? resolve(false) : reject(new Error('Não foi possível comprovar API parada.')));
      socket.setTimeout(3000, () => { socket.destroy(); reject(new Error('Verificação de API sem resposta.')); });
    });
    if (listening) throw new Error('Pare a API/worker dev antes da manutenção.');
  }
}

export async function repairGoogleProofLink(root, docker, environment) {
  if (process.platform !== 'win32' || environment.ASPNETCORE_ENVIRONMENT !== 'Development')
    throw new Error('Manutenção restrita ao Development local.');
  await requireApiStopped();
  const google = googleEnvironment(root);
  const privateDirectory = realpathSync(path.join(root, 'local-data/google-forms-prova'));
  const configPath = realpathSync(path.join(privateDirectory, 'repair-config.json'));
  if (path.dirname(configPath) !== privateDirectory || spawnSync('git', ['check-ignore', '--quiet', '--', configPath], { cwd: root }).status !== 0)
    throw new Error('Configuração da manutenção deve permanecer no diretório privado ignorado.');
  const repair = JSON.parse(readFileSync(configPath, 'utf8'));
  if (repair.account !== 'aluno.a@example.test' || typeof repair.expectedEmail !== 'string' || !repair.expectedEmail ||
      typeof repair.expectedLinkedAt !== 'string' || !/^[a-f0-9]{64}$/.test(repair.expectedFingerprint) ||
      typeof repair.formId !== 'string' || !/^[A-Za-z0-9_-]{1,200}$/.test(repair.formId))
    throw new Error('Configuração de manutenção inválida.');
  const repairsDirectory = path.join(privateDirectory, 'repairs');
  if (!existsSync(repairsDirectory)) mkdirSync(repairsDirectory, { mode: 0o700 });
  if (lstatSync(repairsDirectory).isSymbolicLink() || realpathSync(repairsDirectory) !== repairsDirectory)
    throw new Error('Diretório de manutenção deve permanecer no local privado.');
  const backup = path.join(repairsDirectory, randomUUID() + '.protected');
  for (const privatePath of [backup, google.Google__KeysPath]) {
    if (spawnSync('git', ['check-ignore', '--quiet', '--', privatePath], { cwd: root }).status !== 0)
      throw new Error('Backup e chave devem permanecer ignorados.');
  }
  const sql = `SELECT json_build_object('subject',l."Subject",'issuer',l."Issuer",'email',l."Email",'linkedAt',l."LinkedAt") FROM "GoogleIdentityLink" l JOIN "AspNetUsers" u ON u."Id"=l."UserId" WHERE u."Email"='aluno.a@example.test' AND u."Role"='aluno';`;
  const inspected = spawnSync(docker, ['compose', '--env-file', '.env.development', '-p', 'reconexao-dev', '-f', 'infra/compose.dev.yaml',
    'exec', '-T', 'db', 'psql', '-At', '-v', 'ON_ERROR_STOP=1', '-U', 'reconexao_dev_owner', '-d', 'reconexao_dev', '-c', sql],
    { cwd: root, encoding: 'utf8' });
  if (inspected.status !== 0) throw new Error('Não foi possível verificar o vínculo esperado.');
  let link;
  try { link = JSON.parse(inspected.stdout.trim()); } catch { throw new Error('Vínculo único esperado não encontrado.'); }
  if (link.email !== repair.expectedEmail || link.issuer !== 'https://accounts.google.com' ||
      typeof link.subject !== 'string' || !link.subject || link.linkedAt !== repair.expectedLinkedAt ||
      createHash('sha256').update(JSON.stringify([link.issuer, link.subject, link.email, link.linkedAt])).digest('hex') !== repair.expectedFingerprint)
    throw new Error('O vínculo atual diverge do estado aprovado.');
  const match = /^(.*T\d{2}:\d{2}:\d{2})(?:\.(\d{1,7}))?([+-]\d{2}:\d{2}|Z)$/.exec(link.linkedAt);
  if (!match) throw new Error('Instante do vínculo inválido.');
  const linkedAt = match[1] + '.' + (match[2] ?? '').padEnd(7, '0') + (match[3] === 'Z' ? '+00:00' : match[3]);
  const result = spawnSync('dotnet', ['run', '--no-build', '--no-launch-profile', '--project', 'src/backend/Reconexao.Api', '--', '--repair-google-proof-link'], {
    cwd: root, encoding: 'utf8', env: { ...process.env, ...environment, ...google,
      Repair__Account: 'aluno.a@example.test', Repair__ExpectedIssuer: link.issuer,
      Repair__ExpectedSubject: link.subject, Repair__ExpectedEmail: link.email,
      Repair__ExpectedLinkedAt: linkedAt, Repair__FormId: repair.formId, Repair__BackupPath: backup },
  });
  if (result.status !== 0) throw new Error('Correção recusada; verificar estado antes de qualquer nova tentativa.');
  const lines = result.stdout.trim().split(/\r?\n/);
  let summary;
  for (const line of lines) { try { const value = JSON.parse(line); if (value.status === 'repaired') summary = value; } catch { /* Ignore output that is not the maintenance result. */ } }
  if (!summary || summary.removedLinks !== 1 || !Number.isInteger(summary.invalidatedAttempts))
    throw new Error('Resultado de manutenção exige conferência; não repetir automaticamente.');
  console.log(JSON.stringify({ status: 'repaired', removedLinks: summary.removedLinks, invalidatedAttempts: summary.invalidatedAttempts }));
}
