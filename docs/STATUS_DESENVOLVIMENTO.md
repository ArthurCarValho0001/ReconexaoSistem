# Estado do desenvolvimento integral

14/12/2026 — Homologação independente (Claude Code) do gerenciador nativo: navegação real no Chrome (admin, alunos A/B, desktop e celular), 19 verificações de segurança e integridade, 6 defeitos corrigidos (H1–H6). Regressão: .NET 176/176, Playwright 44/44 + 30/30 + 6/6 + 1/1, migrations clean/upgrade, npm/NuGet sem vulnerabilidades. [PR #14](https://github.com/ArthurCarValho0001/ReconexaoSistem/pull/14) mergeado com autorização de Arthur (main `c041c28`). PR #12 encerrado sem merge, substituído pelos PRs #13/#14. Sem aceite formal e sem produção. [Evidência](evidencias/HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14.md) · [roteiro para testes pessoais](ROTEIRO_TESTE_FORMULARIOS_NATIVOS.md) · [o que falta](PENDENCIAS.md#consolidado-em-14122026--o-que-falta-para-concluir-o-reconexão-i-e-ii).

D33 — ordem posterior de Arthur: retirar integralmente a operação Google Forms e OAuth dedicado. Plataforma exclusivamente nativa; tabelas/migrações/evidências anteriores são arquivo histórico, não integração ativa. Esta decisão substitui orientações de coexistência/pausa/sync abaixo. Remoção IMPLEMENTADA/VALIDADO_LOCAL em14/12: backend175/175, regressão navegador44/44, nativos reais6/6, controles30/54/10; builds e schema/histórico preservados. [Evidência D33](evidencias/RETIRADA_FORMS_D33.md).

13/12/2026 — D32 IMPLEMENTADO / VALIDADO_LOCAL: gerenciador nativo, editor, preenchimento, categorias,3FM e coexistência Google. Build limpo;277/277 .NET,47/47 regressão Playwright anterior,54/54 catálogo controlado,30/30 nativos controlados e6/6 nativos reais. Migrations limpa/upgrade18 e Dev persistente preservado com backup. Publicado no [PR#13](https://github.com/ArthurCarValho0001/ReconexaoSistem/pull/13), draft para revisão. Sem aceite ou produção; instrumento/matriz/vetores oficiais e integração PR#12 pendentes. [Evidência final](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md).

Em 13/12 o SDK .NET 10.0.405 e os runtimes 10.0.16 foram instalados a partir do canal oficial, e o `global.json` passou a fixar 10.0.405. A API passou a rodar em 10.0.16, com regressão 206/206, nenhum pacote vulnerável e Google Forms funcionando em Dev. [Evidência da atualização](evidencias/ATUALIZACAO_DOTNET_2026_12_13.md)

Em 13/12 Arthur reautorizou a conta Google proprietária em Dev, e os três formulários sincronizaram sem erro. Respostas, revisões e conclusões ficaram idênticas ao backup de 10/12, sem duplicação e sem pontos lançados. A pendência da autorização expirada está encerrada; as provas reais com novos envios seguem pendentes. [Evidência da reautorização](evidencias/REAUTORIZACAO_GOOGLE_2026_12_13.md)

Em 10/12 a homologação integrada com API e PostgreSQL reais confirmou 206/206 no VSTest, 47/47 no Playwright real, 54/54 no controlado, o ensaio de restauração em Test, a migration PointAwardOwner com FKs validadas e os dois retestes administrativos. Três defeitos e um aviso de segurança NuGet foram corrigidos. Dev persistente migrado com backup prévio. [Evidência da homologação](evidencias/HOMOLOGACAO_CLAUDE_2026_12_10.md)

Em 09/12 a cópia isolada confirmou a regressão integrada de 205 casos e o reteste do Day. Permanecem pendentes os dois percursos administrativos no navegador, a restauração documentada, a instalação do Vite corrigido e a demonstração persistente. [Evidência da continuidade](evidencias/CONTINUIDADE_2026_12_09.md)

Em 07/12/2026, no Test local, o EF confirmou as 16 migrations aplicadas, inclusive as sete que estavam pendentes. O teste focal de vigência passou com PostgreSQL real. A suíte completa do binário disponível executou 184 testes, com 183 aprovados e uma falha no Day. A fixture agora usa uma data anterior para que 23h59 de Brasília seja sempre um instante passado. A recompilação com auditoria NuGet ficou bloqueada por NU1900. Resultado local em `local-data/test-results/reconexao-real.trx`.
 
O Chrome confirmou login de aluno e administrador, revogação de sessão do aluno e logout com API e PostgreSQL reais em Test. A API respondeu em https://localhost:5001/health/ready e o frontend em https://localhost:5173. A disponibilidade depende dos processos locais. Docker Engine não autorizou o acesso ao pipe, impedindo o ensaio de restauração. Árvore de trabalho na branch task/t04-forms-prova, HEAD b987241. Nenhum aceite adicional concedido.

## Cobertura dos 33 critérios

| Critérios | Estado | Evidência ou lacuna | Código, interface e verificação associada |
|---|---|---|---|
| C01 | Parcial | Pedido inicial idempotente a partir do checkout verificado. Origem de preço e adaptador de checkout real pendentes. | PurchasePayments.cs, PurchaseActivation.cs / /api/admin/payments, PurchaseActivationPanel.tsx / PurchaseActivationTests.cs, ActivationRouteTests.cs |
| C02 | Parcial | Confirmação, convite e ativação passaram com PostgreSQL Test. Gateway real pendente. | PurchasePayments.cs, PurchaseActivation.cs / /api/admin/payments, PurchaseActivationPanel.tsx / PurchaseActivationTests.cs, ActivationRouteTests.cs |
| C03 | Parcial | Reversão idempotente e acesso independente passaram no Test. Gateway real pendente. | PurchasePayments.cs, PurchaseActivation.cs / /api/admin/payments, PurchaseActivationPanel.tsx / PurchaseActivationTests.cs, ActivationRouteTests.cs |
| C04 | Implementado | Vigência de dois anos. O teste focal passou em PostgreSQL Test, incluindo replay da concessão e acesso aos seis meses. | LearningAccess.cs / /api/student/learning/access, OperationsPanels.tsx / EntryPolicyTests.cs |
| C05 | Aceito anteriormente | Aceite histórico. AuthTests passou no release.trx, incluindo concorrência e revogação. | Auth.cs / /api/auth, AuthPanel.tsx / AuthTests.cs, ReportTests.cs |
| C06 | Aceito anteriormente | Aceite histórico. AuthTests e ReportTests passaram para perfis e recursos privados. | Auth.cs / /api/auth, AuthPanel.tsx / AuthTests.cs, ReportTests.cs |
| C07 | Aceito anteriormente | Aceite histórico. ReportTests passou com validação Unicode e ausência de pontos. | Reports.cs / área de relatos / ReportTests.cs |
| C08 | Aceito anteriormente | Aceite histórico. Consulta administrativa e paginação passaram em ReportTests. | Reports.cs / área de relatos / ReportTests.cs |
| C09 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C10 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C11 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C12 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C13 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C14 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C15 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C16 | Implementado | Testes de lógica cobrem 199/200 e vigência. Em 14/12 a navegação real confirmou que 200 pontos abrem o módulo e o exercício do Reconexão II. | LearningAccess.cs, Points.cs, PointsRanking.cs / /api/admin/ranking, PointsPanel.tsx / EntryPolicyTests.cs, LearningLogicTests.cs |
| C17 | Implementado | Importação concorrente com PostgreSQL preservou um lançamento. Testes de clique e replay também passaram. | LearningAccess.cs, Points.cs, PointsRanking.cs / /api/admin/ranking, PointsPanel.tsx / EntryPolicyTests.cs, LearningLogicTests.cs |
| C18 | Parcial | Gravação privada no TestServer confirmou 3.999/4.000 ms, replay e dez pontos. Falta reprodução pelo player com vídeo completo e provedor. | LearningVideos.cs, LearningCatalog.cs / /api/admin/videos, /api/student/videos, PrivateFileUpload.tsx / LearningLogicTests.cs, PrivateMaterialTests.cs |
| C19 | Parcial | Clique e gravação têm chaves distintas. Validação com gravação real pendente. | LearningVideos.cs, LearningCatalog.cs / /api/admin/videos, /api/student/videos, PrivateFileUpload.tsx / LearningLogicTests.cs, PrivateMaterialTests.cs |
| C20 | Parcial | CatalogExerciseTests comprovou preservação de fatos e ledger após alterações de publicação e arquivo. Proteção do módulo com histórico segue em aberto. | LearningCatalog.cs, Points.cs / /api/student/catalog / CatalogExerciseTests.cs |
| C21 | Implementado | Última vaga e limite de capacidade validados com transações concorrentes. P13 continua pendente. | LearningClasses.cs / /api/admin/classes, OperationsPanels.tsx / EntryPolicyTests.cs |
| C22 | Parcial | PDF e MP4 privados com autorização administrativa e limites locais. Verificação isolada de concorrência, cancelamento e tamanho de MP4. Reprodução real, provedor e limites P10/P12 pendentes. | LearningVideos.cs, LearningCatalog.cs / /api/admin/videos, /api/student/videos, PrivateFileUpload.tsx / LearningLogicTests.cs, PrivateMaterialTests.cs |
| C23 | Parcial / VALIDADO_LOCAL nativo | Motor decimal e relatório sintéticos testados; instrumento/matriz/vetores oficiais e homologação pendentes. | ThreeFmEngine.cs, NativeFormsValidation.cs, NativeThreeFmResult.tsx / NativeFormsThreeFmEngineTests e E2E nativo |
| C24 | Parcial / VALIDADO_LOCAL nativo | Editor nativo completo e versões/resultados protegidos; sem publicação de instrumento oficial ou aceite. | NativeForms.cs, NativeFormsPanel.tsx / NativeFormsTests e native-forms.spec.ts |
| C25 | Parcial / VALIDADO_LOCAL nativo | D33: testes locais reais passaram; homologação independente de 14/12 repetiu em navegador real e API/PostgreSQL; sem aceite formal. | EntryPolicy/NativeForms/ActivityCompletion; testes 176 e E2E 6; evidências RETIRADA_FORMS_D33 e HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14 |
| C26 | Implementado | Extrato e ranking exercitados na regressão. P15 permanece pendente. | LearningAccess.cs, Points.cs, PointsRanking.cs / /api/admin/ranking, PointsPanel.tsx / EntryPolicyTests.cs, LearningLogicTests.cs |
| C27 | Parcial | Player de arquivos locais só em Development. Prova de produção, auditoria de publicação e política de retenção pendentes. | Program.cs, Auth.cs / Rotas autenticadas e adaptadores locais / AuthTests.cs, NotificationTests.cs |
| C28 | Parcial | Em 10/12 o ensaio passou no PostgreSQL Test com 38 tabelas e 13 sequências conferidas. Recuperação em outro cluster pendente. | scripts/verify-test-restore.mjs / Operação local / Ensaio real pendente |
| C29 | Parcial | Chrome real em Test confirmou entrada, viewport móvel e teclado na página pública. Em 10/12 a navegação de admin e alunos A/B em três larguras e a busca de aluno após recarregar passaram com API real. Matriz com APIs controladas passou em três larguras. | main.tsx, AppShell.tsx / Navegação do aluno e do administrador / learning.spec.ts |
| C30 | Parcial | Vigência no servidor, proteção de rotas e preservação de histórico. Reteste de vencimento e links já emitidos pendente. | LearningAccess.cs / /api/student/learning/access, OperationsPanels.tsx / EntryPolicyTests.cs |
| C31 | Parcial | Fila, reprocessamento e chave estável passaram no Test. Entrega por provedor real pendente. | NotificationOutbox.cs, NotificationService.cs / /api/admin/notifications, NotificationPanel.tsx / NotificationTests.cs, learning.spec.ts |
| C32 | Parcial | Oferta preservada em replay no Test. A correção dos centavos na interface passou em três larguras. Em 10/12 o valor salvo e relido no PostgreSQL manteve os centavos e o formato 1.234,56 passou a ser aceito. Gateway e P19 seguem pendentes. | RenewalPricing.cs, PurchasePayments.cs / /api/admin/renewal-price, OperationsPanels.tsx / PurchaseActivationTests.cs; P19 pendente |
| C33 | Bloqueado | Contagem de renovação antecipada/tardia e fronteiras P19. | RenewalPricing.cs, PurchasePayments.cs / /api/admin/renewal-price, OperationsPanels.tsx / PurchaseActivationTests.cs; P19 pendente |

Os aceites históricos permanecem distintos da validação D33. Os resultados anteriores não devem ser usados para declarar a integração retirada como vigente; consultar a evidência D33 para a revisão atual.

## Retomada

1. Em PowerShell normal, iniciar o Docker Desktop e confirmar
   `docker --context desktop-linux info`. Validar as migrações e os testes
   no banco descartável antes de migrar o dev persistente. Consultar
   [execução local](EXECUCAO_LOCAL.md).
2. Em um workspace com escrita em `.git`, criar ou reutilizar
   `task/reconexao-desenvolvimento-integral`, conferir o diff e versionar os
   incrementos preservados. O remoto estava público em 06/12/2026.
3. Validar cadastro de exercícios, upload de PDFs, ativação e outbox em Test. Conectar os adaptadores externos após escolha do fornecedor. Ver [retomada de integração](evidencias/CATALOGO_ATIVACAO_FILA.md).
4. (Superado por D33: não há mais prova Google a fazer; formulários são nativos.) Day continua com cinco
   perguntas variáveis para a data de Brasília. Aplicam-se gate inicial, único
   acompanhamento quando cadastrado para a atividade e abertura após 30 dias
   de calendário. O prazo não é do Day e o Day não bloqueia por ausência.
   A especificação do 3FM segue pendente.

Ver [evidência desta rodada](evidencias/CATALOGO_OPERACAO_E_PAGAMENTOS.md)
e [evidência do ledger de Forms](evidencias/LEDGER_FORMS_E_NAVEGACAO.md).

## D32 — transição nativa em andamento

Gerenciador nativo autorizado na missão de 13/12/2026. Não exige mais Google Forms para novos questionários nem espera pelas perguntas oficiais para construir infraestrutura 3FM. C23/C24 continuam sem aceite e dependem de homologação do instrumento/matriz/vetores finais. A [evidência](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md) distingue baseline, código e validação final. Não reinterpretar referências históricas acima como estado atual da nova entrega.
