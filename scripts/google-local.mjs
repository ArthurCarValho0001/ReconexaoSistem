import { readFileSync, readdirSync, realpathSync } from 'node:fs';
import path from 'node:path';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

export function googleEnvironment(root) {
  if (process.platform !== 'win32') throw new Error('A proteção local Google desta prova requer Windows.');
  const directory = realpathSync(path.join(root, 'local-data/google-forms-prova'));
  const matches = { link: [], owner: [] };
  const callbacks = {
    link: 'https://localhost:5001/api/google/link/callback',
    owner: 'https://localhost:5001/api/admin/google/forms/callback',
  };
  for (const name of readdirSync(directory).filter(name => name.endsWith('.json'))) {
    const filename = realpathSync(path.join(directory, name));
    if (path.dirname(filename) !== directory) throw new Error('Arquivo OAuth deve permanecer no diretório local privado.');
    let web;
    try { web = JSON.parse(readFileSync(filename, 'utf8').replace(/^\uFEFF/, '')).web; }
    catch { continue; }
    if (!web || !Array.isArray(web.redirect_uris)) continue;
    const roles = Object.keys(callbacks).filter(role => web.redirect_uris.includes(callbacks[role]));
    if (roles.length !== 1) throw new Error('Callbacks locais ambíguos.');
    const ignored = spawnSync('git', ['check-ignore', '--quiet', '--', filename], { cwd: root }).status === 0;
    if (!ignored || web.project_id !== 'reconexao-t04-teste' || typeof web.client_id !== 'string' || !web.client_id ||
        typeof web.client_secret !== 'string' || !web.client_secret || web.auth_uri !== 'https://accounts.google.com/o/oauth2/auth' ||
        web.token_uri !== 'https://oauth2.googleapis.com/token') throw new Error('Configuração OAuth local inválida.');
    matches[roles[0]].push({ filename, id: web.client_id });
  }
  if (matches.link.length !== 1 || matches.owner.length !== 1 || matches.link[0].id === matches.owner[0].id)
    throw new Error('São necessários dois clientes OAuth distintos e sem duplicatas.');
  return {
    Google__Enabled: 'true',
    GoogleLink__CredentialsPath: matches.link[0].filename,
    GoogleFormsOwner__CredentialsPath: matches.owner[0].filename,
    Google__KeysPath: path.join(directory, 'keys-dev'),
  };
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  try {
    googleEnvironment(fileURLToPath(new URL('../', import.meta.url)));
    console.log('PASSOU: dois clientes Web distintos, projeto/callbacks/campos/ignore válidos. Valores não exibidos; sem autorização Google.');
  } catch {
    console.error('Falha na configuração Google local. Confira arquivos ignorados, projeto, callbacks e duplicatas; valores não exibidos.');
    process.exitCode = 1;
  }
}
