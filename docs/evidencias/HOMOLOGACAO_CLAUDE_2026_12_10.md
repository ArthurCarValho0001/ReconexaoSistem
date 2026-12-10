# Evidência da homologação técnica integrada — 10/12/2026

- Estado: VALIDADO_INTEGRACAO para os itens listados abaixo. Nenhum critério recebeu aceite novo.
- Data, autor, branch e commit: 09–10/12/2026 (Brasília), Claude Code, `integracao/claude-code`, a partir de `48c7cca` sobre a main `0ed3009`.
- Requisitos e critérios: regressão integral; reteste administrativo de Google Forms e da navegação geral; C14, C16–C17, C21, C26, C28, C29, C32.
- Alterações e migrações: nenhuma migration nova. Pacotes ASP.NET Core Identity, EF Core e `dotnet-ef` em 10.0.16. Três correções de interface/teste.
- Ambiente e versões: Windows 11, PowerShell normal, Docker 29.9.2, PostgreSQL 18 (Test 55433 descartável, Dev 55432 persistente), SDK .NET 10.0.402 (runtime 10.0.13), Node 24.22.2, npm 11, Vite 7.3.8 instalado conforme lockfile, Chrome com Playwright 1.64.1. Worktree isolado em `ReconexaoSistem-Claude`; checkout principal e worktree OAuth intocados.

| Teste / comando ou passos | Resultado real | Evidência sanitizada |
|---|---|---|
| `https://localhost:5001/health/ready` e `https://localhost:5173` | 200 `{"status":"ready"}` e 200 | `local-data/api-test.log`, `api-dev.log` |
| `node scripts/local.mjs migrate-test` | 17 migrations, última `20261208220000_PointAwardOwner` | consulta a `__EFMigrationsHistory` |
| `node scripts/local.mjs test` (VSTest, código de 48c7cca) | 206/206 aprovados, 2 min 15 s | `local-data/test-results/baseline.trx` |
| Mesma suíte após pacotes 10.0.16 e limpeza da fixture E2E | 206/206 aprovados, 2 min 7 s | `local-data/test-results/final.trx` |
| `AppliedPointAwardOwnerMigrationValidatesEveryLedgerRow` e `PointAwardOwnerMigrationPreservesExistingRows` (órfão sim/não) | Aprovados | TRX acima |
| FK de `PointAwards` em Test (`pg_constraint`) | 4 FKs com `convalidated = t` e `ON DELETE RESTRICT`, inclusive `FK_PointAwards_AspNetUsers_UserId`; 0 órfãos | consulta psql |
| Playwright com API e PostgreSQL reais (`test-entry-prepare` → suíte → `test-entry-cleanup`) | 47/47 | `local-data/e2e-real-final.log` |
| Playwright controlado (`playwright.learning.config.ts`, 3 larguras) | 54/54, incluindo o novo caso de preço 1.234,56 | saída do comando |
| Playwright offline com API parada | 1/1 | saída do comando |
| Varredura de menus em Chrome: admin, aluno A, aluno B × 1366/768/360 | Todos os menus abriram; sem exceção JS; sem overflow horizontal; sessão preservada ao recarregar | `local-data/crawl-test/report.json` e capturas |
| Percursos admin com escrita em Test | Concessão manual, módulo e aula publicados, turma com 1 vaga, alocação de A, recusa de B com 409 “limite de vagas”, reunião e aviso publicados, convite inválido recusado (400) e válido salvo, busca de aluno antes e depois de recarregar, preço de renovação, agenda de notificações, ranking | `local-data/flow-test/*.png` |
| Percurso do aluno A após as operações | Conteúdos, reunião com “Abrir reunião”, aviso sem execução de HTML, turma alocada, comunidade e vigência de dois anos exibidos | idem |
| Sonda HTTP de autorização (132 requisições: anônimo, A, B, admin) | Anônimo 401 em rotas privadas; aluno 403 em rotas admin; admin 403 em rotas de aluno; POST admin sem CSRF 400; nenhum 2xx indevido. 503 apenas onde a integração Google está desabilitada em Test | `local-data/authz-probe.mjs` |
| `node scripts/local.mjs verify-test-restore` | PASSOU: pg_dump/pg_restore com 38 tabelas e 13 sequências conferidas | saída do comando |
| `npm audit` | 0 vulnerabilidades | saída do comando |
| `dotnet list package --vulnerable --include-transitive` (fontes online, sem NU1900) | Antes: Identity 10.0.13 moderado (GHSA-47j5-f64q-w7xc). Depois: nenhum pacote vulnerável | saída do comando |
| Preço de renovação relido no PostgreSQL Test (`RenewalPrice`) | Entradas “199,9”, “0,10” e “297,00” gravadas como 19990, 10 e 29700 centavos, com histórico preservado; “abc”, “0” e “1.234,56” (antes da correção) recusados sem gravar | consulta psql |
| Dev persistente: backup `pg_dump -Fc`, `migrate`, `auth-demo` | Backup em `local-data/backups/dev-antes-migracao-20261210-0002.dump`; 6 → 17 migrations; 3 usuários preservados; senhas preservadas | consultas psql |
| Reteste administrativo Google Forms em Dev (`api-google`) | Catálogo com 3 formulários carregado sem erro de Console/Network; respostas importadas abrem; autorização da proprietária pede nova autorização | `local-data/flow-dev/g1-google-admin.png` |

## Achados

1. Moderado, segurança — `Reconexao.Api.csproj`: Identity 10.0.13 coberto por GHSA-47j5-f64q-w7xc (CVE-2026-136581, DoS, publicado em 10/12/2026). Corrigido para 10.0.16 com EF Core e `dotnet-ef` alinhados; locks regenerados; 206/206. Permanece pendente atualizar o runtime da máquina e de produção para ASP.NET Core 10.0.16 (SDK 10.0.405) e o `global.json`, o que exige instalação no computador.
2. Baixo, UX — `LearningCatalogPanel.tsx`: salvar módulo, aula ou material fechava o editor sem retorno, diferentemente de turmas e reuniões. Agora exibe “Registro salvo.”. Retestado no navegador.
3. Baixo, UX — `OperationsPanels.tsx`: o preço `1.234,56` era recusado com mensagem sobre casas decimais. Agora aceita o agrupamento brasileiro quando há vírgula decimal; `1.234` sem vírgula continua recusado por ambiguidade. Teste de regressão no E2E controlado; reteste real gravou R$ 297,00 e manteve centavos após recarregar.
4. Teste — `e2e/*.spec.ts`: a suíte com API real atinge o limitador de 20 logins por minuto e falhava de forma intermitente com “Muitas tentativas”. O helper `realLogin.ts` aguarda a janela seguinte; o limitador não foi alterado.
5. Procedimento — os specs de relatos exigem `test-entry-prepare`, e a suíte .NET exige `test-entry-cleanup` antes de rodar (60 falhas por `IX_GoogleActivityDefinition_Kind` quando a fixture fica no banco). Não é defeito do produto; a ordem está registrada aqui.

Respostas negativas esperadas observadas: 401 em `/api/auth/session` antes do login; 403 do gate inicial e da vigência para alunos sem inicial ou sem acesso; 503 de Google com integração desabilitada em Test; 409 de vaga esgotada; 400 de convite inválido.

## Limitações

- Google real: a autorização da proprietária em Dev expirou. Nova sincronização, C10, C12, C13 e C15 dependem de Arthur autorizar a conta proprietária no navegador.
- Vídeo e PDF: upload local e player só são habilitados por configuração; a regressão cobre limiar de 40%, replay e arquivos privados no TestServer. Reprodução de MP4 completo e provedor de vídeo continuam pendentes (P10/P12).
- Pagamentos: somente operações simuladas; gateway P09 não escolhido. C33 bloqueado por P19, C23/C24 pela fórmula oficial do 3FM (P08).
- Dev de demonstração: aluno A sem acesso comercial e sem inicial em Dev, por regra de não conceder acesso real; a navegação mostra o gate.
- Dados criados em Test nesta rodada são fictícios (módulo, aula, turma, reunião, aviso, convite, preço, concessão a `aluno.a@example.test`).
