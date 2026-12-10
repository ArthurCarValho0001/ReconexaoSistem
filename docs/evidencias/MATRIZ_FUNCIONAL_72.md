# Matriz funcional das 72 rotas

Base de auditoria local `5347ded`. Cada linha identifica o contrato a verificar, o consumidor e onde há cobertura. O teste de registro subiu a aplicação no TestServer com configuração de Development, Test e Production. A configuração Production usou proteção de dados efêmera da fixture e uma conexão de Test. Os conjuntos de rotas continham 72, 70 e 69 entradas respectivamente.

Em Development, o teste executou a política de autorização de cada uma das 62 rotas protegidas com os perfis aluno e admin em memória. O teste de Test identificou os dez pares públicos de método e caminho. Essas verificações não exercitam a autorização por objeto, a sessão persistida, as queries dos handlers nem as regras de vigência.

A coluna HTTP registra perfil e status observados no TestServer em audit-http-release.tsv, com as fixtures da regressão release.trx. As rotas exclusivas de Development usaram o host de mídia com banco Test. Os códigos descrevem respostas recebidas. A persistência e o percurso de navegador dependem do teste específico.

| Método e rota | Registro | Perfil | Contrato ou efeito a comprovar | Referência de cobertura | Interface | HTTP observado |
|---|---|---|---|---|---|---|
| GET `/api/admin/dashboard` | Todos | Admin | Indicadores agregados | EntryPolicyTests | AdminDashboard | admin 200, aluno 403, anon 401 |
| GET `/api/admin/students` | Todos | Admin | Pesquisa por e-mail e paginação | ActivationRouteTests (anônimo), learning.spec | AdminStudents | admin 200, anon 401 |
| GET `/api/auth/csrf` | Todos | Público | Emissão de token CSRF e cookie | ActivationRouteTests, AuthTests | AuthPanel | admin 200, aluno 200, anon 200 |
| POST `/api/auth/login` | Todos | Público | Validação de credenciais e substituição da sessão | AuthTests | AuthPanel | admin 200, aluno 200, anon 200, anon 400, anon 401 |
| GET `/api/auth/session` | Todos | Sessão | Identidade da sessão atual | AuthTests | AuthPanel | aluno 200, anon 401 |
| POST `/api/auth/logout` | Todos | Sessão | Revogação da sessão | AuthTests | AuthPanel | aluno 204, aluno 400, anon 401 |
| POST `/api/auth/forgot-password` | Todos | Público | Pedido de recuperação e entrega local | AuthTests | AuthPanel | aluno 202, anon 202, anon 400, anon 429, anon 503 |
| POST `/api/auth/reset-password` | Todos | Público | Validação do token e revogação das sessões | AuthTests | AuthPanel | aluno 204, aluno 400, anon 204, anon 400 |
| GET `/api/admin/session` | Todos | Admin | Perfil administrativo | AuthTests | Diagnóstico por API | admin 200, aluno 403, anon 401 |
| GET `/api/admin/community` | Todos | Admin | Leitura do convite | EntryPolicyTests | CommunityPanel | admin 200 |
| POST `/api/admin/community` | Todos | Admin | Validação e alteração do convite | EntryPolicyTests | CommunityPanel | admin 200 |
| POST `/api/student/community/open` | Todos | Aluno | Acesso vigente e crédito único | EntryPolicyTests | CommunityPanel | aluno 200, aluno 403 |
| GET `/api/student/entry` | Todos | Aluno | Estado de entrada e disponibilização de atividades | EntryPolicyTests | StudentEntryPanel | admin 403, aluno 200, anon 401 |
| GET `/api/student/forms/{id:guid}/open` | Todos | Aluno | Publicação, nível, conclusão e liberação | CatalogExerciseTests | StudentEntryPanel, LearningCatalogPanel | aluno 200, aluno 403, aluno 404, aluno 503 |
| GET `/api/student/help` | Todos | Aluno | Orientação antes do inicial | EntryPolicyTests | Texto de ajuda local | aluno 200 |
| GET `/api/student/access` | Todos | Aluno | Regularização antes do inicial | EntryPolicyTests | Texto de orientação local | aluno 200 |
| POST `/api/google/link/start` | Todos | Aluno | Correlação da tentativa de vínculo | GoogleIntegrationTests | GooglePanel | aluno 200, aluno 503 |
| POST `/api/admin/google/forms/start` | Todos | Admin | Início de autorização do responsável | GoogleIntegrationTests | GooglePanel | admin 200, aluno 403 |
| GET `/api/google/link/callback` | Todos | Callback OAuth | Retorno de vínculo, state e correlação | GoogleIntegrationTests, ActivationRouteTests | Retorno do fornecedor | aluno 302, aluno 400, anon 400, anon 503 |
| GET `/api/admin/google/forms/callback` | Todos | Callback OAuth | Retorno do responsável, state e correlação | GoogleIntegrationTests, ActivationRouteTests | Retorno do fornecedor | admin 302, admin 400, anon 503 |
| GET `/api/google/attempts/{id:guid}` | Todos | Sessão | Consulta de tentativa da sessão | GoogleIntegrationTests | GooglePanel | aluno 200 |
| POST `/api/google/attempts/{id:guid}/confirm` | Todos | Sessão | Confirmação da tentativa, consumo único | GoogleIntegrationTests | GooglePanel | admin 200, aluno 200, aluno 400, aluno 404, aluno 409, anon 401 |
| GET `/api/google/link` | Todos | Aluno | Identidade vinculada | GoogleIntegrationTests | GooglePanel | aluno 200 |
| GET `/api/admin/google/forms/status` | Todos | Admin | Estado de autorização Google | GoogleIntegrationTests | GooglePanel | admin 200 |
| GET `/api/admin/google/forms/catalog` | Todos | Admin | Listagem administrativa dos formulários | GoogleIntegrationTests (recusa), learning.spec | GooglePanel | aluno 403 |
| POST `/api/admin/google/forms/catalog` | Todos | Admin | Cadastro, versão e confirmação do operador | GoogleIntegrationTests | GooglePanel | admin 201, admin 400, admin 409 |
| POST `/api/admin/google/forms/catalog/{id:guid}/sync` | Todos | Admin | Sincronização, rollback, concorrência e idempotência | GoogleIntegrationTests, EntryPolicyTests | GooglePanel | admin 200 |
| GET `/api/admin/google/forms/catalog/{id:guid}/responses` | Todos | Admin | Consulta paginada das respostas | GoogleIntegrationTests | GooglePanel | admin 200, aluno 403 |
| POST `/api/admin/google/forms/revoke` | Todos | Admin | Revogação explícita do responsável | GoogleIntegrationTests | GooglePanel | admin 204, admin 400 |
| GET `/api/admin/learning/access` | Todos | Admin | Busca de concessões por e-mail | Cobertura positiva HTTP pendente | OperationsPanels | admin 200 |
| GET `/api/admin/learning/access/expirations` | Todos | Admin | Vencimentos e paginação | EntryPolicyTests, learning.spec | OperationsPanels | admin 200 |
| POST `/api/admin/learning/access/manual` | Todos | Admin | Concessão manual com chave idempotente | EntryPolicyTests | OperationsPanels | admin 200, anon 401 |
| GET `/api/student/learning/access` | Todos | Aluno | Vigência do usuário da sessão | EntryPolicyTests | OperationsPanels | aluno 200 |
| GET `/api/admin/catalog` | Todos | Admin | Leitura de módulos, aulas e materiais do admin | learning.spec (simulado) | LearningCatalogPanel, GooglePanel | admin 200 |
| POST `/api/admin/catalog/modules` | Todos | Admin | Criação e estado de publicação do módulo | EntryPolicyTests, CatalogExerciseTests | LearningCatalogPanel | admin 200 |
| POST `/api/admin/catalog/lessons` | Todos | Admin | Publicação e arquivamento da aula | EntryPolicyTests, CatalogExerciseTests | LearningCatalogPanel | admin 200 |
| POST `/api/admin/catalog/materials` | Todos | Admin | Criação, rascunho e publicação de material | PrivateMaterialTests | LearningCatalogPanel | admin 200 |
| POST `/api/admin/catalog/materials/{id:guid}/file` | Dev/Test | Admin | Upload PDF, limites e rascunho | PrivateMaterialTests, ActivationRouteTests | PrivateFileUpload | admin 200, admin 400, admin 409, admin 413, aluno 403, anon 401 |
| GET `/api/student/catalog` | Todos | Aluno | Visibilidade por nível, vigência e publicação | CatalogExerciseTests, EntryPolicyTests | LearningCatalogPanel | aluno 200, aluno 403, anon 401 |
| GET `/api/student/catalog/materials/{id:guid}/download` | Todos | Aluno | Download privado, arquivo e publicação | PrivateMaterialTests, ActivationRouteTests | LearningCatalogPanel | aluno 200, aluno 404, anon 401 |
| GET `/api/admin/classes` | Todos | Admin | Listagem, vagas e quantidade de alocados | EntryPolicyTests, learning.spec | OperationsPanels | admin 200 |
| GET `/api/admin/classes/{id:guid}/enrollments` | Todos | Admin | Alunos alocados, paginação e limites | EntryPolicyTests | OperationsPanels | admin 200, admin 400 |
| POST `/api/admin/classes` | Todos | Admin | Cadastro e alteração da capacidade | EntryPolicyTests | OperationsPanels | admin 200, admin 409 |
| POST `/api/admin/classes/{id:guid}/allocate` | Todos | Admin | Alocação concorrente e limite de vagas | EntryPolicyTests | OperationsPanels | admin 200, admin 409 |
| GET `/api/student/classes` | Todos | Aluno | Listagem das próprias turmas | EntryPolicyTests | OperationsPanels | aluno 200 |
| GET `/api/admin/events` | Todos | Admin | Leitura administrativa das reuniões e avisos | learning.spec (simulado) | LearningEventsPanel | admin 200 |
| POST `/api/admin/events/meetings` | Todos | Admin | Configuração de janela, público e link | EntryPolicyTests | LearningEventsPanel | admin 200 |
| POST `/api/admin/events/notices` | Todos | Admin | Criação e alteração do aviso | Cobertura positiva HTTP pendente | LearningEventsPanel | admin 200, admin 400 |
| GET `/api/student/events` | Todos | Aluno | Listagem de eventos visíveis, sigilo do link | EntryPolicyTests | LearningEventsPanel | aluno 200 |
| POST `/api/student/events/meetings/{id:guid}/join` | Todos | Aluno | Ingresso na janela permitida e crédito único | EntryPolicyTests | LearningEventsPanel | aluno 200, aluno 403 |
| POST `/api/admin/videos` | Todos | Admin | Cadastro de vídeo local, duração e vínculo | Cobertura positiva HTTP pendente | LearningVideoPanel | admin 200 |
| POST `/api/admin/videos/{id:guid}/availability` | Dev | Admin | Atualização da janela da gravação | learning.spec (simulado) | LearningVideoPanel | admin 200 |
| POST `/api/admin/videos/{id:guid}/file` | Dev | Admin | Upload de MP4 privado e limite de bytes | LearningLogicTests (armazenamento), learning.spec | PrivateFileUpload | admin 204 |
| GET `/api/student/videos/{id:guid}` | Todos | Aluno | Metadados e progresso do aluno | Cobertura positiva HTTP pendente | LearningVideoPanel | aluno 200 |
| GET `/api/student/videos/{id:guid}/media` | Todos | Aluno | Leitura privada e Range | ActivationRouteTests (negativa e Range isolado) | LearningVideoPanel | aluno 200, aluno 404, anon 401 |
| POST `/api/student/videos/{id:guid}/playback` | Todos | Aluno | Criação de sessão de reprodução | Cobertura positiva HTTP pendente | LearningVideoPanel | aluno 200 |
| POST `/api/student/videos/{id:guid}/observe` | Todos | Aluno | Sequência, trechos únicos e limiar de conclusão | LearningLogicTests (domínio) | LearningVideoPanel | aluno 200 |
| GET `/api/admin/notifications` | Todos | Admin | Fila administrativa e contagem por estado | ActivationRouteTests (anônimo), learning.spec | NotificationPanel | admin 200, anon 401 |
| POST `/api/admin/notifications/process` | Todos | Admin | Processamento e idempotência | NotificationTests (serviço) | NotificationPanel | admin 200 |
| POST `/api/admin/notifications/retry` | Todos | Admin | Reagendamento e processamento | NotificationTests (serviço), learning.spec | NotificationPanel | admin 200 |
| GET `/api/pontos/meus` | Todos | Aluno | Saldo e últimos lançamentos do próprio aluno | EntryPolicyTests, CatalogExerciseTests | PointsPanel | admin 403, aluno 200, anon 401 |
| GET `/api/admin/ranking` | Todos | Admin | Saldo por aluno e paginação | EntryPolicyTests | OperationsPanels | admin 200, aluno 403 |
| GET `/health/live` | Todos | Público | Saúde do processo | FoundationTests, ActivationRouteTests | Sonda | aluno 200, anon 200 |
| GET `/health/ready` | Todos | Público | Prontidão do banco e marcador | FoundationTests | Sonda | aluno 200, anon 200, anon 503 |
| GET `/api/foundation` | Todos | Público | Marcador de fundação | FoundationTests | main | aluno 200, anon 200, anon 503 |
| POST `/api/admin/payments/{orderId:guid}/invitation` | Todos | Admin | Reemissão de convite da compra | PurchaseActivationTests | PurchaseActivationPanel | admin 200 |
| POST `/api/auth/activate` | Todos | Público | Validação de CSRF, convite e ativação | PurchaseActivationTests, ActivationRouteTests | PurchaseActivationPanel | anon 200, anon 400 |
| GET `/api/admin/payments` | Todos | Admin | Compras por e-mail | PurchaseActivationTests | OperationsPanels | admin 200 |
| GET `/api/admin/renewal-price` | Todos | Admin | Consulta do preço vigente | learning.spec (simulado) | OperationsPanels | admin 200 |
| POST `/api/admin/renewal-price` | Todos | Admin | Validação e atualização de preço | PurchaseActivationTests | OperationsPanels | admin 200 |
| POST `/api/relatos` | Todos | Aluno | Registro privado, autor e limite de caracteres | ReportTests | ReportsPanel | admin 403, aluno 201, aluno 400, aluno 403, aluno 503, anon 401 |
| GET `/api/admin/relatos` | Todos | Admin | Consulta administrativa paginada | ReportTests | ReportsPanel | admin 200, admin 400, aluno 403, anon 401 |

## Contratos HTTP exercitados sem banco

O TestServer confirmou 200 e a propriedade status em /health/live, 503 com o título documentado nos dois callbacks com Google desabilitado, emissão de CSRF e rejeição da ativação inválida. O teste de ativação também conferiu 401 nas requisições anônimas de alunos, notificações, catálogo, mídia e material privado. A leitura parcial e o intervalo insatisfatório foram exercitados em um handler de mídia isolado. Os testes de perfis em memória não provam que cada rota responde corretamente após login.
