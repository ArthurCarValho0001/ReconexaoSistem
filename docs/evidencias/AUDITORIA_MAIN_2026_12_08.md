# Auditoria do Reconexão I e II em 08/12/2026

Base do GitHub `0ed3009c93994c93fc5fab9e531b7882daf082ce`. Codex, branch local `task/auditoria-integral`, em cópia isolada. A comparação do GitHub com `56d4d92` retornou 148 arquivos modificados ou adicionados. Os hashes Git desses 148 arquivos foram conferidos contra o conector. Os demais coincidiram com a árvore do ancestral. A base anterior às correções contém 242 arquivos. O checkout T04 de Arthur possui alterações próprias.

**Estado da rodada: VALIDADO_LOCAL parcialmente. Homologação integrada pendente.**

## Verificações de 08 e 09/12, horário de Brasília

| Verificação | Resultado | Alcance |
|---|---|---|
| `npm.cmd run build` | PASSOU | TypeScript e Vite 7.3.7, 49 módulos compilados |
| `dotnet restore Reconexao.slnx --locked-mode` | BLOQUEADO | NU1301 por DNS. Com o cache do usuário, NU1900 por indisponibilidade da auditoria de pacotes |
| `dotnet build Reconexao.slnx --no-restore -m:1` | PASSOU | SDK 10.0.402, ativos locais de restore com mesmo lockfile, dois avisos NU1900, zero erros |
| VSTest | BLOQUEADO | Falha na comunicação com testhost após 90 s |
| Invocação direta em processo dos métodos compilados de teste, incluindo linhas InlineData | 55/55 PASSARAM | GoogleRecoveryTransportTests, GoogleTransportTests, LearningLogicTests, EntryCalendarTests, ActivationRouteTests e LocalCaptureIsAtomicOnReplayAndDisabledInProduction. Inclui ASP.NET TestServer, limite HTTP e consistência modelo/snapshot EF |
| `RECONEXAO_UI_DIST=1`, Playwright, learning.spec.ts | 48/48 PASSARAM após correção | 16 cenários no Chrome por perfil de viewport 360×800, 768×1024 e 1440×900. Um cenário fixa 360×800. Respostas HTTP da fixture. Nenhuma falha inesperada de console ou de rede nesses cenários. 403/409 esperados nos fluxos de bloqueio/conflito |
| Playwright com Edge instalado, 768×1024 | BLOQUEADO | Processo encerrou antes da criação da página nos 16 cenários. Chrome e Edge usam Chromium, cobertura entre motores também pendente |
| PostgreSQL, concorrência, performance com dados, migrations e consultas reais | BLOQUEADO | Acesso ao pipe do Docker negado. Conexões locais a 55432 e 55433 rejeitadas com EACCES. A migration nova ainda precisa passar em Test |
| Demonstração persistente e fluxos integrados | BLOQUEADO | Chrome reportou ERR_NETWORK_ACCESS_DENIED no frontend :5173 e API :5001/health/ready. Sem login verificado nesta rodada |
| Provedores | NÃO EXECUTADO | Forms real, e-mail e pagamento dependem do ambiente integrado e das configurações do projeto |
| Regressão anterior publicada | Histórico | 183/184 no binário anterior. A data da fixture C14 foi ajustada na base e aguarda execução com PostgreSQL |

## Achados e retestes

1. **Concorrência.** Na sincronização de Forms a transação normal bloqueava o formulário antes do advisory lock do responsável. A transação que registrava falha adquiria esses recursos na ordem inversa. O importador bloqueia o formulário antes de criar um savepoint. Se o fornecedor falha, desfaz a importação até esse ponto e registra a falha ainda na mesma transação. O formulário continua bloqueado nesse intervalo, evitando que um erro antigo sobrescreva um sucesso mais recente. Compilado. Reteste concorrente em PostgreSQL pendente.
2. **Memória do servidor.** O limite de 8 MiB era conferido depois do buffering padrão de HttpClient. O cliente Google agora limita o próprio buffer. Os testes com resposta acima do limite passaram tanto com tamanho declarado quanto com corpo transmitido sem Content-Length. O transporte conserva o código response_too_large.
3. **Histórico de pontos.** A coluna UserId do lançamento carecia de FK para o titular. A migration aditiva PointAwardOwner valida os registros existentes e usa ON DELETE RESTRICT. Em caso de órfão o PostgreSQL deve rejeitar a migration. Conferir o resultado em Test antes de aplicar em Development. Nenhuma limpeza automática. Teste aprovado do modelo, FK e snapshot.
4. **Ruído de console na suíte de interface.** As chamadas auxiliares da tela e o favicon escapavam das respostas locais e chegavam ao DNS. A fixture passa a responder aos quatro endpoints auxiliares e a servir o favicon gerado. As respostas específicas de cada cenário continuam prioritárias. Novo monitor observa console, exceções JS e falhas de rede. Os 48 casos passaram com a verificação ligada.
5. **C20.** A evidência sobre posicionamento de exercícios não demonstra preservação de pontos após arquivar/despublicar aula nem proteção do módulo. O código tem estado Archived e filtros de publicação. Prova integrada dos efeitos em histórico e saldo segue pendente.
6. **Revisão de segurança.** Sessão e selo consultados em banco, identidade do autor obtida da sessão, leitura de relatos restrita ao administrador. Os SQLs raw de bloqueio inspecionados usam comandos fixos. O teste de contrato revisa a lista completa de verbos HTTP e caminhos públicos no TestServer. Permanecem pendentes validação integrada de acesso entre perfis, consultas a objetos, arquivos privados, logs e análise atual de dependências.

## Páginas, componentes e fluxos

| Superfície | Componentes principais | Cobertura e lacunas |
|---|---|---|
| Entrada pública, conta, ativação e sessão | main, AuthPanel, Welcome, PurchaseActivationPanel | Ativação em Chrome e contrato local. Login, logout e recuperação integrados pendentes |
| Home do aluno, inicial e acompanhamento | AppShell, StudentEntryPanel, HomeAccessWarning, PointsPanel, ReportsPanel | Gate, calendário e saldo revisados. Falta percurso integrado com aluno antes/depois do inicial |
| Google e Forms | GooglePanel, GoogleIntegration, GoogleFormsImporter | Cenários Day e versionamento simulados, OIDC com transporte sintético. Falta operação com fornecedor |
| Conteúdos e mídia | LearningCatalogPanel, LearningVideoPanel, PrivateFileUpload | Exercício, upload PDF, metadados MP4 em UI e armazenamento isolado. Falta integração com persistência, expiração e reprodução |
| Reuniões, avisos, turmas e comunidade | LearningEventsPanel, ClassesPanel, CommunityPanel | Clique, link, conflito de vaga e bloqueio de acesso com respostas controladas |
| Administração, ranking e operação comercial | AdminDashboard, AdminStudents, RankingPanel, AccessPanel, NotificationPanel | Navegação, indicadores, vencimentos e retry em UI. Ranking, perfis, pagamentos e entrega de e-mail precisam de validação de ponta a ponta |

## Inventário de endpoints

72 declarações no Development, 70 no Test e 69 fora dos dois ambientes. A coluna de ambiente indica registro da rota. A disponibilidade do handler também pode depender de adaptador, identidade, gate e direito vigente. O perfil indica o controle de entrada previsto pelo código. Callbacks validam protocolo e correlação. A listagem é estática. O teste de metadados compara o conjunto público de Test com o contrato permitido.

| Método | Rota | Perfil | Ambiente | Arquivo e linha na cópia corrigida¹ |
|---|---|---|---|---|
| GET | `/api/admin/dashboard` | Admin | Todos | AdminDashboard.cs:9 |
| GET | `/api/admin/students` | Admin | Todos | AdminStudents.cs:8 |
| GET | `/api/auth/csrf` | Público | Todos | Auth.cs:74 |
| POST | `/api/auth/login` | Público | Todos | Auth.cs:89 |
| GET | `/api/auth/session` | Sessão | Todos | Auth.cs:90 |
| POST | `/api/auth/logout` | Sessão | Todos | Auth.cs:91 |
| POST | `/api/auth/forgot-password` | Público | Todos | Auth.cs:92 |
| POST | `/api/auth/reset-password` | Público | Todos | Auth.cs:93 |
| GET | `/api/admin/session` | Admin | Todos | Auth.cs:94 |
| GET | `/api/admin/community` | Admin | Todos | Community.cs:29 |
| POST | `/api/admin/community` | Admin | Todos | Community.cs:31 |
| POST | `/api/student/community/open` | Aluno | Todos | Community.cs:32 |
| GET | `/api/student/entry` | Aluno | Todos | EntryPolicy.cs:60 |
| GET | `/api/student/forms/{id:guid}/open` | Aluno | Todos | EntryPolicy.cs:61 |
| GET | `/api/student/help` | Aluno | Todos | EntryPolicy.cs:62 |
| GET | `/api/student/access` | Aluno | Todos | EntryPolicy.cs:63 |
| POST | `/api/google/link/start` | Aluno | Todos | GoogleIntegration.cs:73 |
| POST | `/api/admin/google/forms/start` | Admin | Todos | GoogleIntegration.cs:74 |
| GET | `/api/google/link/callback` | Callback OAuth | Todos | GoogleIntegration.cs:75 |
| GET | `/api/admin/google/forms/callback` | Callback OAuth | Todos | GoogleIntegration.cs:76 |
| GET | `/api/google/attempts/{id:guid}` | Sessão | Todos | GoogleIntegration.cs:77 |
| POST | `/api/google/attempts/{id:guid}/confirm` | Sessão | Todos | GoogleIntegration.cs:78 |
| GET | `/api/google/link` | Aluno | Todos | GoogleIntegration.cs:79 |
| GET | `/api/admin/google/forms/status` | Admin | Todos | GoogleIntegration.cs:85 |
| GET | `/api/admin/google/forms/catalog` | Admin | Todos | GoogleIntegration.cs:90 |
| POST | `/api/admin/google/forms/catalog` | Admin | Todos | GoogleIntegration.cs:91 |
| POST | `/api/admin/google/forms/catalog/{id:guid}/sync` | Admin | Todos | GoogleIntegration.cs:92 |
| GET | `/api/admin/google/forms/catalog/{id:guid}/responses` | Admin | Todos | GoogleIntegration.cs:93 |
| POST | `/api/admin/google/forms/revoke` | Admin | Todos | GoogleIntegration.cs:94 |
| GET | `/api/admin/learning/access` | Admin | Todos | LearningAccess.cs:80 |
| GET | `/api/admin/learning/access/expirations` | Admin | Todos | LearningAccess.cs:81 |
| POST | `/api/admin/learning/access/manual` | Admin | Todos | LearningAccess.cs:82 |
| GET | `/api/student/learning/access` | Aluno | Todos | LearningAccess.cs:83 |
| GET | `/api/admin/catalog` | Admin | Todos | LearningCatalog.cs:75 |
| POST | `/api/admin/catalog/modules` | Admin | Todos | LearningCatalog.cs:78 |
| POST | `/api/admin/catalog/lessons` | Admin | Todos | LearningCatalog.cs:79 |
| POST | `/api/admin/catalog/materials` | Admin | Todos | LearningCatalog.cs:80 |
| POST | `/api/admin/catalog/materials/{id:guid}/file` | Admin | Dev/Test | LearningCatalog.cs:81 |
| GET | `/api/student/catalog` | Aluno | Todos | LearningCatalog.cs:83 |
| GET | `/api/student/catalog/materials/{id:guid}/download` | Aluno | Todos | LearningCatalog.cs:84 |
| GET | `/api/admin/classes` | Admin | Todos | LearningClasses.cs:43 |
| GET | `/api/admin/classes/{id:guid}/enrollments` | Admin | Todos | LearningClasses.cs:44 |
| POST | `/api/admin/classes` | Admin | Todos | LearningClasses.cs:45 |
| POST | `/api/admin/classes/{id:guid}/allocate` | Admin | Todos | LearningClasses.cs:46 |
| GET | `/api/student/classes` | Aluno | Todos | LearningClasses.cs:47 |
| GET | `/api/admin/events` | Admin | Todos | LearningMeetings.cs:58 |
| POST | `/api/admin/events/meetings` | Admin | Todos | LearningMeetings.cs:59 |
| POST | `/api/admin/events/notices` | Admin | Todos | LearningMeetings.cs:60 |
| GET | `/api/student/events` | Aluno | Todos | LearningMeetings.cs:62 |
| POST | `/api/student/events/meetings/{id:guid}/join` | Aluno | Todos | LearningMeetings.cs:63 |
| POST | `/api/admin/videos` | Admin | Todos | LearningVideos.cs:62 |
| POST | `/api/admin/videos/{id:guid}/availability` | Admin | Dev | LearningVideos.cs:65 |
| POST | `/api/admin/videos/{id:guid}/file` | Admin | Dev | LearningVideos.cs:66 |
| GET | `/api/student/videos/{id:guid}` | Aluno | Todos | LearningVideos.cs:69 |
| GET | `/api/student/videos/{id:guid}/media` | Aluno | Todos | LearningVideos.cs:70 |
| POST | `/api/student/videos/{id:guid}/playback` | Aluno | Todos | LearningVideos.cs:71 |
| POST | `/api/student/videos/{id:guid}/observe` | Aluno | Todos | LearningVideos.cs:72 |
| GET | `/api/admin/notifications` | Admin | Todos | NotificationService.cs:128 |
| POST | `/api/admin/notifications/process` | Admin | Todos | NotificationService.cs:137 |
| POST | `/api/admin/notifications/retry` | Admin | Todos | NotificationService.cs:139 |
| GET | `/api/pontos/meus` | Aluno | Todos | Points.cs:105 |
| GET | `/api/admin/ranking` | Admin | Todos | PointsRanking.cs:8 |
| GET | `/health/live` | Público | Todos | Program.cs:58 |
| GET | `/health/ready` | Público | Todos | Program.cs:59 |
| GET | `/api/foundation` | Público | Todos | Program.cs:73 |
| POST | `/api/admin/payments/{orderId:guid}/invitation` | Admin | Todos | PurchaseActivation.cs:38 |
| POST | `/api/auth/activate` | Público | Todos | PurchaseActivation.cs:39 |
| GET | `/api/admin/payments` | Admin | Todos | PurchasePayments.cs:69 |
| GET | `/api/admin/renewal-price` | Admin | Todos | RenewalPricing.cs:35 |
| POST | `/api/admin/renewal-price` | Admin | Todos | RenewalPricing.cs:36 |
| POST | `/api/relatos` | Aluno | Todos | Reports.cs:20 |
| GET | `/api/admin/relatos` | Admin | Todos | Reports.cs:21 |

¹ Em GoogleIntegration.cs os números refletem a configuração atualizada do cliente HTTP.

## Revisão dos 33 critérios

[Critérios aprovados](../CRITERIOS_ACEITE.md) e [matriz por ID, componente e teste](../STATUS_DESENVOLVIMENTO.md).

| Estado registrado no início da rodada | Critérios |
|---|---|
| Aceite histórico | C05–C08 |
| Implementados com provas de alcance variável | C04, C14, C16, C17, C21, C26 |
| Parciais | C01–C03, C09–C13, C15, C18–C20, C22, C25, C27–C32 |
| Bloqueados por decisão ou insumo | C23 e C24 (fórmula e vetores oficiais do 3FM), C33 (P19 para renovação) |

Nenhum critério recebeu novo aceite. C28 também exige publicação e rollback documentados e restauração isolada. Para C29 ainda faltam teclado, labels, mensagens e navegador adicional nos fluxos integrados. Para C30 falta reusar links emitidos antes da suspensão ou do vencimento. C14 segue prioritário na primeira regressão integrada. O caminho documentado é preparar e migrar o banco Test, executar a suíte recém-compilada e depois verificar a demonstração no dev persistente.

## Reteste de 09/12

A main foi consultada novamente no GitHub e permaneceu no mesmo SHA. O build .NET passou com dois NU1900 e as 55 verificações diretas passaram. O build de produção do frontend passou. Em src/frontend, com RECONEXAO_UI_DIST=1, o comando npm run test:e2e -- --config playwright.learning.config.ts executa a matriz. A rodada final passou em 30,3 s (48/48). Apenas o mock específico de cada cenário negativo permite sua mensagem HTTP esperada. Docker continuou inacessível e a sessão recebeu EACCES nas quatro portas testadas. A regressão integrada e a demonstração persistente seguem pendentes.
