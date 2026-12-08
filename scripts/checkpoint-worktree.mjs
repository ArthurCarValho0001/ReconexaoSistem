import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { execFileSync } from 'node:child_process';

const git = (...args) => execFileSync('git', args, { maxBuffer: 128 * 1024 * 1024 });
const digest = data => createHash('sha256').update(data).digest('hex');
const root = git('rev-parse', '--show-toplevel').toString().trim();
process.chdir(root);
const backups = path.resolve('local-data/backups');
const head = git('rev-parse', 'HEAD').toString().trim();
function verify(dir) {
  const manifest = JSON.parse(fs.readFileSync(path.join(dir, 'manifest.json'), 'utf8'));
  const bundle = path.join(dir, 'base.bundle');
  git('bundle', 'verify', bundle);
  if (!git('bundle', 'list-heads', bundle).toString().split(/\r?\n/).some(line => line.startsWith(manifest.head + ' ')) ||
      digest(fs.readFileSync(bundle)) !== manifest.bundleSha256 ||
      digest(fs.readFileSync(path.join(dir, 'workspace.patch'))) !== manifest.diffSha256) throw Error('Base ou patch divergente.');
  for (const entry of manifest.entries) {
    const file = path.resolve(dir, 'files', entry.file);
    if (!file.startsWith(path.join(dir, 'files') + path.sep)) throw Error('Caminho inválido no manifesto.');
    if (entry.deleted ? fs.existsSync(file) : digest(fs.readFileSync(file)) !== entry.sha256) throw Error('Cópia divergente.');
  }
  console.log(dir, manifest.entries.length, manifest.head);
}
const previous = process.argv[2];
if (previous) {
  if (path.basename(previous) !== previous || previous.startsWith('.')) throw Error('Informe o nome do checkpoint local.');
  verify(path.join(backups, previous));
} else {
  const dir = path.join(backups, 'integral-' + Date.now());
  git('check-ignore', path.relative(root, dir));
  fs.mkdirSync(dir);
  const names = (...args) => git(...args).toString().split('\0').filter(Boolean);
  const tracked = new Set(names('diff', '--name-only', '-z', 'HEAD'));
  const files = new Set([...tracked, ...names('ls-files', '--others', '--exclude-standard', '-z')]);
  const entries = [];
  for (const file of files) {
    if (!/^(docs|scripts|src|tests)\//.test(file) || /(^|\/)(\.env($|\.)|[^/]*\.(pfx|pem|key|p12)$)/i.test(file))
      throw Error('Arquivo fora do conjunto de fontes esperado. Revise antes de incluir.');
    if (!fs.existsSync(file)) { entries.push({ file, tracked: tracked.has(file), deleted: true }); continue; }
    if (!fs.lstatSync(file).isFile()) throw Error('O checkpoint aceita somente arquivos regulares.');
    const target = path.join(dir, 'files', file);
    fs.mkdirSync(path.dirname(target), { recursive: true });
    fs.copyFileSync(file, target);
    entries.push({ file, tracked: tracked.has(file), sha256: digest(fs.readFileSync(file)) });
  }
  const bundle = path.join(dir, 'base.bundle');
  git('bundle', 'create', bundle, 'HEAD');
  const patch = git('diff', '--binary', 'HEAD', '--');
  fs.writeFileSync(path.join(dir, 'workspace.patch'), patch);
  fs.writeFileSync(path.join(dir, 'manifest.json'), JSON.stringify({
    head, entries, diffSha256: digest(patch), bundleSha256: digest(fs.readFileSync(bundle)),
  }, null, 2));
  verify(dir);
}
