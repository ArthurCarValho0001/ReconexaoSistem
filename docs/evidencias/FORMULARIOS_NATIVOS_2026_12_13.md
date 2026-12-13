# Evidência — gerenciador nativo de formulários

- Estado: IMPLEMENTADO / VALIDADO_LOCAL. Sem aceite ou produção.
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
| Módulo nativo final, migração, segurança, UI e regressão final | CONCLUÍDO nos cenários do fechamento abaixo | resultados reais detalhados abaixo |

## Riscos e dependências

- PR #12 altera checks de categoria, migrations, modelo EF e importador: integração futura deve preservar ambos os históricos e os triggers, sem merge automático.
- Instrumento oficial, dimensões/matriz/vetores finais e homologação metodológica não recebidos. Fixtures permanecem explicitamente sintéticas, isoladas do oficial.
- Retenção e exclusão de dados pessoais pendentes; nenhum purge automático.
- Nenhuma autorização Google revogada, Form externo alterado ou produção acessada.
- O uso das portas 5011/5183 nesta branch preserva os processos existentes em 5001/5173.

## Revisões

Backend analisou regras de domínio antes de editar; principal responde pela integração. Revisões de QA e segurança finais ainda serão registradas, separando leitura de execução e resultado de aceite.

## Fechamento técnico — 13/12/2026

Estado: IMPLEMENTADO / VALIDADO_LOCAL, incluindo PostgreSQL, API e navegador reais locais. Não é ACEITO nem homologação metodológica definitiva. Commit de implementação: `d626e3525415854225b62c7149d5d3321d17434d` (documentação de fechamento pode ter commits posteriores).

| Verificação final / comando | Resultado real | Evidência local |
|---|---|---|
| Build .NET após integração e controle de pausa | PASSOU, 0 erros/avisos | saída real |
| Build TypeScript/Vite após correções QA | PASSOU | executado pelo agente frontend, dist desta branch |
| `node scripts/local.mjs test --logger trx;LogFileName=native-release-final.trx` | PASSOU **277/277**, 2m23s | `tests/Reconexao.IntegrationTests/TestResults/native-release-final.trx` |
| Reteste de formulários/rotas/catálogo/entrada após paginação | PASSOU **101/101**, 41s | `native-reviewed-retest.trx` |
| `node scripts/verify-native-migrations.mjs` após triggers finais | PASSOU clean18 e upgrade18 | bancos temporários removidos; histórico legado fictício idêntico |
| Playwright anterior: `RECONEXAO_E2E_URL=https://localhost:5183 npm ... test:e2e` | PASSOU **47/47**, 1,5min | suíte anterior combina fluxos reais e casos controlados já existentes |
| Playwright catálogo/operação, `RECONEXAO_UI_DIST=1`, `playwright.learning.config.ts` | PASSOU **54/54**, 360/768/1440px | dist da branch; APIs controladas identificadas |
| Playwright nativo controlado, `playwright.native.config.ts` | PASSOU **30/30**, 360/1440px | executado pelo frontend; dist da branch, sem servidor Claude |
| `node scripts/verify-native-e2e.mjs` final | PASSOU **6/6**, 27,5s, desktop1440/mobile390 | API/PG reais em banco temporário limpo, sem Google; banco removido |
| Capturas nativas finais | Inspecionadas visualmente no desktop; testes verificaram ausência de overflow desktop/mobile | `local-data/native-e2e/artifacts-1797200271812` |
| `npm audit --audit-level=low` | PASSOU, 0 vulnerabilidades | saída real |
| `dotnet list Reconexao.slnx package --vulnerable --include-transitive` | PASSOU, nenhum pacote vulnerável, fonte NuGet online | saída real, sem NU1900 |
| `node scripts/prepare-native-demo.mjs` | PASSOU; backup139973 bytes; Dev18 migrations; histórico/contas/vínculos e identidade/status de autorização preservados | `local-data/backups/dev-before-native-1797199751535.dump` privado/ignorado |
| `node scripts/seed-native-demo.mjs`, primeira execução e repetição | PASSOU; dois rascunhos sintéticos e simulação3FM100%; repetição preservou; logins admin/aluno confirmados | nenhum instrumento publicado, resposta oficial, ponto ou direito comercial criado |
| `git diff --check`, revisão de caminhos/diff e padrões comuns de segredos | PASSOU após corrigir linhas vazias finais | sem dump, chave, token, configuração ou senha local versionados |

A prova real nativa cobriu Home com inicial sem Google, liberação de gate no servidor, editor, exercício pelo módulo do catálogo, seis tipos, autosave/recarga, confirmação, +10 único/replay, consulta administrativa, CSV neutralizado, 40 perguntas em etapas, resultado geral100%, radar, nove barras, histórico próprio e acesso admin negado ao aluno. A conta B conclui o inicial uma vez; o segundo viewport confirma a conclusão preservada e o mesmo saldo. Fixtures são sintéticas e não representam vetores oficiais.

## Achados, correções e retestes

1. Primeira regressão integrada:272/274, duas falhas do inventário antigo72/62 rotas após acrescentar17. Corrigido com conjunto explícito das17 novas rotas, mantendo autorização/ambientes;276/276 depois,277/277 final. Nenhum teste enfraquecido.
2. QA encontrou paginação ausente, Days antigos ocupando lista, exercício nativo fora do catálogo, identidade inicial reservada após apagar rascunho, orientação Google indevida na Home e tipo incompatível ao trocar para3FM. Corrigidos e revalidados por leitura independente. O guard `validEntry` teve residual para inicial exclusivamente nativo, também corrigido e coberto por teste controlado e E2E real.
3. Segurança encontrou offsets válidos sem UTC no Save e metadados de rascunho futuro acessíveis a concluinte. Corrigidos, testes novos passaram e revalidação independente por leitura confirmou. Paginação de histórico próprio completada.
4. Primeiras provas nativas reais: erros de roteiro (localizador de status ambíguo, espera de etapa/logout) e um500 por índice `IX_GoogleActivityDefinition_ThreeFm` do PR#12 já aplicado no Test compartilhado, ausente da main. Índice concorrente preservado; artefatos sintéticos `e2e-*` desta rodada removidos de forma delimitada. O runner passou a criar sua própria base limpa no cluster Test. Resultado final6/6; não foi removida proteção para fazer testes passarem.
5. CLI `gh` e Python não estão disponíveis. GitHub MCP substituiu gh; edição foi feita com Node/PowerShell. Sem instalação global ou desativação de proteção.
6. Uma tentativa de iniciar a API Test antes do runner anterior terminar encontrou porta5011 ocupada; processo concorrente preservado e a API só foi retomada após a conclusão. Não afetou o resultado final.

## Revisões independentes

Backend implementou e validou o incremento68/68. Frontend implementou e validou30/30 controlados finais. QA e segurança participaram em papéis separados, sem editar código ou executar banco/suítes; principal integrou, corrigiu e executou regressão277/277,47/47 anterior e6/6 real. Revalidações por leitura fecharam os achados conhecidos. Segurança também revisou `Google:FormsEnabled`: sem novo bypass relevante nos caminhos examinados. O teste de pausa verifica catálogo/status/start/sync/OIDC e ausência de revogação; a leitura de respostas históricas durante pausa foi conferida no código, não por esse teste.

## Operação e limites finais

Demonstração Development: frontend `https://localhost:5183`, API `https://localhost:5011`, banco Dev persistente55432. Processos existentes5001/5173 e worktree Claude preservados. Dois rascunhos Dev marcados DEMONSTRAÇÃO SINTÉTICA permitem explorar editor e simulação; publicação sintética é recusada em Dev/Production. A conta do aluno mantém seu gate/acesso verdadeiro, sem concessão comercial ou conclusão falsa. Senhas somente na configuração ignorada e na resposta final autorizada, nunca neste documento.

`Google:FormsEnabled=false` pausa novos cadastros/sync e o worker Forms, preservando vínculo OIDC, tokens/consentimento e GETs de histórico quando `Google:Enabled=true`. Não foi acionado no Dev real. Não cancela um sync já iniciado; aplicar por configuração/reinício controlado após homologação. `NativeForms:Enabled=false` suspende rotas nativas sem apagar dados.

Pendentes: instrumento oficial40 perguntas/alternativas, matriz semântica, agregação e vetores finais do3FM; homologação independente/aceite; política de retenção; integração coordenada do PR#12. Esta branch parte da main atual e não integra automaticamente o PR#12. Não aplicar as duas migrations/branches por sobreposição indiscriminada: revisar checks, índice3FM, snapshots/triggers e compatibilidade de importação. Não executar versão antiga da API sobre futuras conclusões nativas com FKs Google nulas sem integrar o modelo atualizado. Nenhum merge ou produção.

Publicação concluída: [PR#13](https://github.com/ArthurCarValho0001/ReconexaoSistem/pull/13), draft direcionado à main. Base permaneceu1fb907f. Push autorizado realizado sem force; sem merge/deploy. Handoff e matriz incluídos no PR.
