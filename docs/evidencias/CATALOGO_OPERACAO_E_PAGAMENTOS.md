# Evidência de catálogo, operação e pagamentos

- Estado: IMPLEMENTADO nos fluxos descritos. Validação integrada e aceite pendentes.
- Data e base: 04/12/2026, `task/t04-forms-prova`, HEAD `b987241`, trabalho local.
- Requisitos: R02–R14, R24, R25 e R29 parcialmente cobertos. Matriz de 33 critérios em [estado](../STATUS_DESENVOLVIMENTO.md).
- Migrações aditivas: `20261204164103_LearningCatalogAndOperations` e `20261204164516_PurchasePaymentsFoundation`.
- Ambiente: Windows, .NET 10, PostgreSQL via Npgsql, React/Vite e Chrome Playwright.

| Teste ou comando | Resultado | Evidência |
|---|---|---|
| `dotnet build Reconexao.slnx --no-restore -m:1` | PASSOU | API e testes compilados com zero erros e avisos. |
| `npm.cmd --prefix src/frontend run build` | PASSOU | TypeScript, Vite e bundle de produção. |
| `dotnet ef migrations has-pending-model-changes --no-build --project src/backend/Reconexao.Api` | PASSOU | Modelo alinhado ao snapshot. |
| `dotnet ef migrations script 20261204160651_FormPointsLedger --idempotent --no-build --project src/backend/Reconexao.Api` | PASSOU | SQL gerado para as duas migrações, sem execução no banco. |
| Playwright `entry.spec.ts` e `learning.spec.ts` contra o bundle compilado | PASSOU | 13/13 Chrome com rotas HTTP interceptadas. Nove regressões e quatro casos novos. API simulada, configuração temporária removida. |
| `dotnet test tests/Reconexao.IntegrationTests --no-build --filter FullyQualifiedName~LearningLogicTests` | BLOQUEADO | VSTest não conectou ao testhost, mesmo com teste sem dependência de PostgreSQL. |
| Invocação direta de `LearningLogicTests` e `EntryCalendarTests` compilados | PASSOU | 28/28 casos com asserções Xunit em console temporário, sem banco ou rede. A integração pelo VSTest segue pendente. |
| `node scripts/local.mjs test-db-up` | BLOQUEADO | Docker Linux Engine sem pipe. Testes de acesso, concorrência, clique e eventos financeiros escritos e compilados. |
| `git diff --check` | PASSOU | Avisos de LF/CRLF, sem erros de espaços. |
| `git switch -c task/reconexao-catalogo-operacao` | BLOQUEADO | Escrita de refs negada. Aprovação de sandbox automaticamente rejeitada pela política Granular. |

## Implementação e verificações pendentes

- `LearningAccess.cs`, `RenewalPricing.cs` e `PurchasePayments.cs`: acesso
  comercial, vigência, nível II, alertas de vigência na tela, preço administrável
  e estado financeiro interno. Um adaptador real deve autenticar eventos antes
  de chamar o processamento. Renovação antecipada/tardia, reversão de renovação,
  convite e notificações por e-mail seguem pendentes. Datas excepcionais do
  primeiro período retornam conflito até decisão P19.
- `LearningCatalog.cs`: módulos e aulas com ordem e publicação, arquivos PDF
  privados e arquivamento de aulas. Nenhuma exclusão destrutiva é exposta.
  `EntryPolicy.cs` reaproveita Forms comuns para exercícios independentes com
  abertura protegida pela vigência, sem mudar a elegibilidade histórica de
  eventos Google. A associação a módulos/aulas e a prova de bloqueio do link
  externo ainda precisam de implementação/validação próprias.
- `LearningClasses.cs` e `LearningMeetings.cs`: alocação administrativa, janela
  definida pelo admin, edição, cancelamento, reativação, avisos e acesso a link.
  A alocação bloqueia casos com vínculo em outra turma até resolver P13.
  A reunião mantém o público definido ao ser publicada para preservar avisos.
- `LearningVideos.cs`, `Points.cs` e `LearningVideoPanel.tsx`: MP4 local e
  progresso persistido, união de intervalos e crédito atômico. Apenas no
  Development, observações a 1x e intervalo máximo de 20 segundos para o
  adaptador local. A margem/velocidade de produção precisa de aprovação em P07.
  O navegador continua sendo uma origem de telemetria, com validação
  conservadora no servidor. Nenhum arquivo real foi colocado no banco ou Git.
- `PointsRanking.cs` e `AdminDashboard.cs`: extrato de saldos acumulados,
  contagem de acesso vigente e cliques da última reunião elegível. Ordenação
  estável para paginação dos saldos iguais, sem posição ou desempate oficial.
  Clique é acesso ao link. Medição de presença externa e evasão segue aberta.
- Frontend: `AppShell.tsx`, `LearningCatalogPanel.tsx`, `LearningEventsPanel.tsx`,
  `LearningVideoPanel.tsx`, `OperationsPanels.tsx`, `learningApi.tsx`,
  `StudentEntryPanel.tsx`, `AdminDashboard.tsx` e `style.css`.
- As rotas e o modelo foram ligados em `Program.cs`, `FoundationDbContext.cs`
  e `FoundationDbContextModelSnapshot.cs`. `Reconexao.Api.csproj` habilita
  acesso dos testes às funções de lógica. A migração mantém as anteriores.
- Testes adicionados em `LearningLogicTests.cs`, `EntryPolicyTests.cs` e
  `learning.spec.ts`. `playwright.config.ts` inclui a nova suíte.
  Revisão sequencial nessa sessão.
- Documentos atualizados: `STATUS_DESENVOLVIMENTO.md`, `ESTADO_PROJETO.md`,
  `PLANO_ENTREGAS.md`, `CONTRATOS_API.md`, `MODELO_DADOS.md` e `EXECUCAO_LOCAL.md`.
- Development e contas de demonstração preservados. O Docker bloqueou
  aplicação da migração e preparação de uma demonstração integrada.
