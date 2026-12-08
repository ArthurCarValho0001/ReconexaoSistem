# Estado do desenvolvimento integral

Em 07/12/2026, no Test local, o EF confirmou as 16 migrations aplicadas, inclusive as sete que estavam pendentes. O teste focal de vigência passou com PostgreSQL real. A suíte completa do binário disponível executou 184 testes, com 183 aprovados e uma falha no Day. A fixture agora usa uma data anterior para que 23h59 de Brasília seja sempre um instante passado. A recompilação com auditoria NuGet ficou bloqueada por NU1900. Resultado local em `local-data/test-results/reconexao-real.trx`.
 
O Chrome confirmou login de aluno e administrador, revogação de sessão do aluno e logout com API e PostgreSQL reais em Test. A API respondeu em https://localhost:5001/health/ready e o frontend em https://localhost:5173. A disponibilidade depende dos processos locais. Docker Engine não autorizou o acesso ao pipe, impedindo o ensaio de restauração. Árvore de trabalho na branch task/t04-forms-prova, HEAD b987241. Nenhum aceite adicional concedido.

## Cobertura dos 33 critérios

| Critérios | Estado | Evidência ou lacuna | Código, interface e verificação associada |
|---|---|---|---|
| C01 | Parcial | Pedido inicial idempotente a partir do checkout verificado. Origem de preço e adaptador de checkout real pendentes. | PurchasePayments.cs, PurchaseActivation.cs / /api/admin/payments, PurchaseActivationPanel.tsx / PurchaseActivationTests.cs, ActivationRouteTests.cs |
| C02 | Parcial | Confirmação, convite com token de uso único, reemissão e ativação ligados à concessão. A prova com PostgreSQL e o fornecedor real estão pendentes. | PurchasePayments.cs, PurchaseActivation.cs / /api/admin/payments, PurchaseActivationPanel.tsx / PurchaseActivationTests.cs, ActivationRouteTests.cs |
| C03 | Parcial | Reversão interna preserva direito independente. Gateway e reteste integrado pendentes. | PurchasePayments.cs, PurchaseActivation.cs / /api/admin/payments, PurchaseActivationPanel.tsx / PurchaseActivationTests.cs, ActivationRouteTests.cs |
| C04 | Implementado | Vigência de dois anos. O teste focal passou em PostgreSQL Test, incluindo replay da concessão e acesso aos seis meses. | LearningAccess.cs / /api/student/learning/access, OperationsPanels.tsx / EntryPolicyTests.cs |
| C05 | Aceito anteriormente | T02. Expiração de sessão conferida em host em memória. Regressão Test bloqueada. | Auth.cs / /api/auth, AuthPanel.tsx / AuthTests.cs, ReportTests.cs |
| C06 | Aceito anteriormente | T02/T03. Regressão de recursos privados e perfis Test bloqueada. | Auth.cs / /api/auth, AuthPanel.tsx / AuthTests.cs, ReportTests.cs |
| C07 | Aceito anteriormente | T03. Validação de relato e ausência de pontos. Regressão Test bloqueada. | Reports.cs / área de relatos / ReportTests.cs |
| C08 | Aceito anteriormente | T03. Consulta administrativa e privacidade do aluno. Regressão Test bloqueada. | Reports.cs / área de relatos / ReportTests.cs |
| C09 | Parcial | Gate depende de conclusão importada. Regressão atual do retorno visual pendente. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C10 | Parcial | Provas reais históricas da conta vinculada. Novas provas dependem de reautorização Google. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C11 | Parcial | Conclusão única e ledger idempotente implementados. Provas anteriores de reprocessamento preservadas. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C12 | Parcial | Versão incompatível tratada na importação. Prova Google real e configuração 3FM pendentes. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C13 | Parcial | Dia pelo horário de Brasília. Prova pelo link direto Google antes/depois da janela pendente. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C14 | Implementado | Unicidade de pontuação de Day por aluno/data. O teste integrado falhou na contagem de conclusões. A correção da data da fixture aguarda recompilação e reteste. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C15 | Parcial | Gate e calendário preservados. Aceite do incremento P03–P06. Prova real de acompanhamento pendente. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C16 | Implementado | Testes de lógica cobrem 199/200 e vigência. Regressão integrada da abertura do catálogo II pendente. | LearningAccess.cs, Points.cs, PointsRanking.cs / /api/admin/ranking, PointsPanel.tsx / EntryPolicyTests.cs, LearningLogicTests.cs |
| C17 | Implementado | Restrições únicas e cenários concorrentes escritos. Reteste integrado pendente. | LearningAccess.cs, Points.cs, PointsRanking.cs / /api/admin/ranking, PointsPanel.tsx / EntryPolicyTests.cs, LearningLogicTests.cs |
| C18 | Parcial | Player MP4 local, segmentos e crédito. Telemetria/provedor de produção e prova integrada com MP4 pendentes. | LearningVideos.cs, LearningCatalog.cs / /api/admin/videos, /api/student/videos, PrivateFileUpload.tsx / LearningLogicTests.cs, PrivateMaterialTests.cs |
| C19 | Parcial | Clique e gravação têm chaves distintas. Validação com gravação real pendente. | LearningVideos.cs, LearningCatalog.cs / /api/admin/videos, /api/student/videos, PrivateFileUpload.tsx / LearningLogicTests.cs, PrivateMaterialTests.cs |
| C20 | Parcial | Exercícios independentes ou associados a módulo/aula. Catálogo filtra publicação e nível, importação consulta histórico no instante do envio. Regressão em Test pendente. | ExercisePlacement.cs, LearningCatalog.cs / /api/student/catalog, GooglePanel.tsx / CatalogExerciseTests.cs |
| C21 | Implementado | Alocação administrativa serializada, limite e replay. Teste concorrente compilado; P13 segue pendente para múltiplas turmas e realocação. | LearningClasses.cs / /api/admin/classes, OperationsPanels.tsx / EntryPolicyTests.cs |
| C22 | Parcial | PDF e MP4 privados com autorização administrativa e limites locais. Verificação isolada de concorrência, cancelamento e tamanho de MP4. Reprodução real, provedor e limites P10/P12 pendentes. | LearningVideos.cs, LearningCatalog.cs / /api/admin/videos, /api/student/videos, PrivateFileUpload.tsx / LearningLogicTests.cs, PrivateMaterialTests.cs |
| C23 | Bloqueado | Cálculo 3FM depende dos vetores oficiais P08. | Especificação P08 pendente / Sem cálculo oficial disponível / Vetores oficiais pendentes |
| C24 | Bloqueado | Editor e versionamento de resultado dependem da especificação oficial P08. | Especificação P08 pendente / Sem cálculo oficial disponível / Vetores oficiais pendentes |
| C25 | Parcial | Perfis e consultas T04 preservados. Prova integrada completa pendente. | EntryPolicy.cs, GoogleFormsImporter.cs / GooglePanel.tsx, StudentEntryPanel.tsx / EntryPolicyTests.cs, GoogleIntegrationTests.cs |
| C26 | Implementado | Extrato próprio, ranking administrativo e indicador de ausência de lançamento recente. Regressão Test e desempate P15 pendentes. | LearningAccess.cs, Points.cs, PointsRanking.cs / /api/admin/ranking, PointsPanel.tsx / EntryPolicyTests.cs, LearningLogicTests.cs |
| C27 | Parcial | Player de arquivos locais só em Development. Prova de produção, auditoria de publicação e política de retenção pendentes. | Program.cs, Auth.cs / Rotas autenticadas e adaptadores locais / AuthTests.cs, NotificationTests.cs |
| C28 | Parcial | Ensaio compara conteúdo das tabelas e posição das sequências. Execução em PostgreSQL Test e recuperação em outro cluster pendentes. | scripts/verify-test-restore.mjs / Operação local / Ensaio real pendente |
| C29 | Parcial | Interface responsiva verificada com API simulada. Comparação com publicação e regressão integrada pendentes. | main.tsx, AppShell.tsx / Navegação do aluno e do administrador / learning.spec.ts |
| C30 | Parcial | Vigência no servidor, proteção de rotas e preservação de histórico. Reteste de vencimento e links já emitidos pendente. | LearningAccess.cs / /api/student/learning/access, OperationsPanels.tsx / EntryPolicyTests.cs |
| C31 | Parcial | Agenda, outbox persistente, processamento, retry e painel implementados. Captura local usa chave estável. Envio real e regressão PostgreSQL pendentes. | NotificationOutbox.cs, NotificationService.cs / /api/admin/notifications, NotificationPanel.tsx / NotificationTests.cs, learning.spec.ts |
| C32 | Parcial | Oferta de renovação versionada no pedido verificado, repetição preserva preço original. Alteração de oferta antes do registro exige revisão. Gateway e cálculo P19 pendentes. | RenewalPricing.cs, PurchasePayments.cs / /api/admin/renewal-price, OperationsPanels.tsx / PurchaseActivationTests.cs; P19 pendente |
| C33 | Bloqueado | Contagem de renovação antecipada/tardia e fronteiras P19. | RenewalPricing.cs, PurchasePayments.cs / /api/admin/renewal-price, OperationsPanels.tsx / PurchaseActivationTests.cs; P19 pendente |

**Resumo:** 4 aceitos anteriormente, 6 implementados com prova integrada
pendente, 20 parciais e 3 bloqueados. Aceite registrado
permanece em 4/33 (12,1%). A matriz mede critérios, não esforço total do projeto.

## Retomada

1. Em PowerShell normal, iniciar o Docker Desktop e confirmar
   `docker --context desktop-linux info`. Validar as migrações e os testes
   no banco descartável antes de migrar o dev persistente. Consultar
   [execução local](EXECUCAO_LOCAL.md).
2. Em um workspace com escrita em `.git`, criar ou reutilizar
   `task/reconexao-desenvolvimento-integral`, conferir o diff e versionar os
   incrementos preservados. O remoto estava público em 06/12/2026.
3. Validar cadastro de exercícios, upload de PDFs, ativação e outbox em Test. Conectar os adaptadores externos após escolha do fornecedor. Ver [retomada de integração](evidencias/CATALOGO_ATIVACAO_FILA.md).
4. Provar Google real com reautorização humana. Day continua com cinco
   perguntas variáveis para a data de Brasília. Aplicam-se gate inicial, único
   acompanhamento quando cadastrado para a atividade e abertura após 30 dias
   de calendário. O prazo não é do Day e o Day não bloqueia por ausência.
   A especificação do 3FM segue pendente.

Ver [evidência desta rodada](evidencias/CATALOGO_OPERACAO_E_PAGAMENTOS.md)
e [evidência do ledger de Forms](evidencias/LEDGER_FORMS_E_NAVEGACAO.md).
