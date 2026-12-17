# Reconexão I e II

Plataforma educacional Reconexão I e II: identidade local, catálogo, conteúdos e turmas, pontuação, formulários nativos (incluindo 3FM), relatórios e operação administrativa.

- Backend: ASP.NET Core (.NET, versão do SDK fixada em `global.json`) com EF Core e PostgreSQL 18 (`src/backend`).
- Frontend: React + TypeScript + Vite (`src/frontend`).
- Testes: integração .NET (`tests/Reconexao.IntegrationTests`), fixtures E2E (`tests/Reconexao.E2EFixtures`) e Playwright (`src/frontend/e2e`).
- Banco local por Docker Compose (`infra/`): Dev em `127.0.0.1:55432` (persistente) e Test em `127.0.0.1:55433` (descartável).

A documentação histórica (requisitos, decisões, evidências e prompts) foi removida do repositório e continua acessível no histórico do Git, no commit `44bfd26`.

## Pré-requisitos

Windows/PowerShell, SDK .NET da versão em `global.json`, Node 24, npm e Docker Desktop.
Credenciais, certificados e chaves ficam em `local-data/`, que é ignorado pelo Git. Nunca versionar segredos nem usar o banco Dev para testes.

## Build

```powershell
dotnet restore Reconexao.slnx --locked-mode
dotnet tool restore
npm.cmd --prefix src/frontend ci
dotnet build Reconexao.slnx --no-restore -m:1
npm.cmd --prefix src/frontend run build
```

## Preparação e serviços

`node scripts/local.mjs setup` gera a configuração local somente quando ausente. Em um checkout novo, reutilize a pasta `local-data/` existente em vez de gerar credenciais novas para um banco que já existe.

```powershell
node scripts/local.mjs docker-info
node scripts/local.mjs db-start
node scripts/local.mjs test-db-up
node scripts/local.mjs migrate
node scripts/local.mjs cert-export
node scripts/local.mjs api            # API Development em https://localhost:5011
npm.cmd --prefix src/frontend run dev  # Vite em https://localhost:5173
```

## Comandos de `scripts/local.mjs`

| Comando | Uso |
| --- | --- |
| `setup`, `auth-setup` | Gera configuração e senhas locais quando ausentes |
| `auth-seed`, `auth-demo`, `auth-seed-test` | Contas fictícias Dev / demonstração / Test |
| `auth-bootstrap-admin` | Cria o primeiro admin a partir de `local-data/bootstrap-admin.json` |
| `db-up`, `db-start`, `db-stop`, `db-recreate`, `db-info` | Banco Dev (`db-recreate` apaga dados) |
| `test-db-up`, `test-db-discard` | Banco Test descartável |
| `migrate`, `migrate-test`, `migration-add` | Migrations EF Core |
| `api`, `api-test` | Sobe a API em Development ou Test |
| `test-entry-prepare`, `test-entry-cleanup` | Fixtures dos testes E2E |
| `test` | Suíte de integração .NET contra o banco Test |
| `verify-storage`, `verify-persistence`, `verify-test-restore` | Verificações de armazenamento e backup |
| `cert-export`, `docker-info` | Certificado HTTPS local e diagnóstico do Docker |

## Testes

```powershell
node scripts/local.mjs migrate-test
node scripts/local.mjs test-entry-cleanup
node scripts/local.mjs test
node scripts/verify-native-migrations.mjs
```

Playwright com API e banco Test:

```powershell
node scripts/local.mjs auth-seed-test
node scripts/local.mjs test-entry-prepare
$env:RECONEXAO_API_URL = 'https://localhost:5011'
node scripts/local.mjs api-test
# Outro terminal:
$env:RECONEXAO_API_URL = 'https://localhost:5011'
npm.cmd --prefix src/frontend run dev -- --port 5183
# Outro terminal:
$env:RECONEXAO_E2E_URL = 'https://localhost:5183'
npm.cmd --prefix src/frontend run test:e2e
```

Configurações adicionais: `playwright.learning.config.ts` e `playwright.native.config.ts` (com `RECONEXAO_UI_DIST=1`). O E2E nativo real roda com `node scripts/verify-native-e2e.mjs`, que cria e remove sua própria base Test. Não rode a fixture E2E em paralelo à suíte .NET.

## Demonstração em Development

```powershell
node scripts/prepare-native-demo.mjs
node scripts/local.mjs api
# Com a API Development no ar:
node scripts/seed-native-demo.mjs
```

O seed só cria rascunhos sintéticos; não publica, não pontua e não redefine senhas. Não executar contra Production.

## Controles

- `NativeForms:Enabled` (padrão `true`): `false` suspende as rotas sem apagar dados.
- `NativeForms:AllowSyntheticPublication`: publicação sintética somente no ambiente Test.
- `Learning__PrivateMaterialsPath` / `Learning__PrivateVideosPath`: pastas de PDF/MP4 privados locais.
