# Evidência — gerenciador nativo de formulários

- Estado: EM IMPLEMENTAÇÃO; baseline VALIDADO_LOCAL. Sem aceite.
- Data/autor/branch: 13/12/2026, Codex, `feat/native-forms-platform`.
- Base inicial: `1fb907f76425b36870aa7d611eff5275e8d86aed`, após `git fetch origin` real.
- Checkout isolado: `C:/Users/Arthur/.codex/worktrees/native-forms-platform/ReconexaoSistem`.
- Requisitos: missão integral de Arthur, D32, R14–R23/R28/R32/R33, D27–D31, especificação FORMULARIOS_NATIVOS.md.
- Ambiente: SDK .NET 10.0.405, Node 24.22.2, PostgreSQL Test 18 em tmpfs, EF 10.0.16, frontend conforme lockfile.

## Auditoria inicial

Checkout principal `task/t04-forms-prova` com numerosas alterações locais pré-existentes: preservado. Worktree Claude `feature/t10-3fm` em `9946c89`: preservado. Branch nova a partir da main atual, sem aplicar patches dos checkouts antigos. Histórico remoto recente: PRs #9, #10 e #11 integrados; PR #12 aberto para 3FM Google. Leitura do PR #12 por conector GitHub confirmou trabalho concorrente. CLI `gh` ausente; conector substituiu a consulta. Primeiro `git fetch` no sandbox falhou por escrita em FETCH_HEAD; repetido com a permissão de ferramenta e concluído.

Documentos de autoridade, arquitetura, dados, contratos, execução, critérios e evidências de homologação/reautorização lidos. Agente backend consultou integralmente documentos de domínio e apresentou contrato de reutilização. Main não continha motor 3FM; o arquivo de cálculo do PR #12 é reaproveitado com atribuição documental, sem merge da branch concorrente. Integração das branches exige revisão independente e não é declarada concluída.

## Comandos e resultados reais

| Comando / verificação | Resultado | Evidência sanitizada |
|---|---|---|
| `git fetch origin`, `git rev-parse origin/main`, histórico, worktrees, consulta PRs | PASSOU após permissão de escrita; main SHA acima, PR #12 aberto | saída das ferramentas |
| `dotnet restore Reconexao.slnx --locked-mode` | PASSOU | 2 projetos restaurados |
| `dotnet tool restore` | PASSOU | dotnet-ef 10.0.16 |
| `npm.cmd --prefix src/frontend ci` | PASSOU | 26 pacotes instalados; audit inicial 0 vulnerabilidades |
| `dotnet build Reconexao.slnx --no-restore -m:1` na base antes da implementação | PASSOU, 0 avisos/erros | saída real |
| `node scripts/local.mjs test --logger trx;LogFileName=native-baseline.trx` na base compilada | PASSOU 206/206, 2m3s | `tests/Reconexao.IntegrationTests/TestResults/native-baseline.trx` ignorado |
| Módulo nativo final, migração, segurança, UI e regressão final | A EXECUTAR | atualizar no fechamento |

## Riscos e dependências

- PR #12 altera checks de categoria, migrations, modelo EF e importador: integração futura deve preservar ambos os históricos e os triggers, sem merge automático.
- Instrumento oficial, dimensões/matriz/vetores finais e homologação metodológica não recebidos. Fixtures permanecem explicitamente sintéticas, isoladas do oficial.
- Retenção e exclusão de dados pessoais pendentes; nenhum purge automático.
- Nenhuma autorização Google revogada, Form externo alterado ou produção acessada.
- O uso das portas 5011/5183 nesta branch preserva os processos existentes em 5001/5173.

## Revisões

Backend analisou regras de domínio antes de editar; principal responde pela integração. Revisões de QA e segurança finais ainda serão registradas, separando leitura de execução e resultado de aceite.
