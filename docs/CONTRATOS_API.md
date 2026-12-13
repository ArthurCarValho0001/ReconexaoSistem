# Contratos antes do paralelismo

Estado: contratos T02/T03 abaixo implementados; demais operações continuam orientação
de especificação, sem alegação de implementação.

T04 implementada e validada localmente, com provas Google parciais A/B, paginação e
inicial real (07/11). Acompanhamento real aguarda 07/12/2026 01:27:46 Brasília;
C12/Day reais e aceite integral pendentes. Arquitetura/configuração em
[T04_FORMS_EXECUCAO](T04_FORMS_EXECUCAO.md), plano histórico em
[T04_FORMS_PROVA](T04_FORMS_PROVA.md). P03–P06 decididas por D27–D30;
nenhuma pontuação implementada. [Contrato de passagem T05](T05_HANDOFF.md).
Rotas reais não incluem importação pública de
resposta/identidade arbitrária fornecida pelo aluno.

Para cada endpoint registrar: método/rota, ator, autorização por recurso, entrada validada,
retorno, erros, idempotência, paginação, efeitos no banco e teste correspondente. OpenAPI
deve refletir implementação real. Nunca confiar em `alunoId` enviado para atuar como outro aluno.

| Operação | Regra de contrato |
|---|---|
| Entrar/sair/consultar sessão | Sessão revogável; saída invalida servidor; sem conteúdo privado no status |
| Vincular Google | State/nonce e tokens verificados no servidor; não vincular pela igualdade não comprovada de e-mail |
| Enviar relato | Autor da sessão; 1..1000 caracteres válidos; confirmação sem expor listagem do aluno |
| Consultar relatos | Admin, paginado; aluno/anônimo negados |
| Consultar atividade | Acesso/nivel/initial gate/janela verificados; não inclui chaves Google |
| Importar submissão | Canal autenticado, identidade vinculada, form/version, timestamp e completude verificados |
| Conceder pontos | Operação interna de domínio; não expor endpoint de produção com valor arbitrário |
| Consultar progresso | Próprio usuário; admin conforme permissão; ledger auditável |
| Notificar pagamento | Assinatura/autenticidade específica do provedor, correlação de pedido, deduplicação |
| Solicitar upload | Admin; URL/credencial limitada; não expor chave mestre |
| Alocar em turma | Admin; transação de vagas e deduplicação |

## Erros

Adotar formato consistente de validação/autenticação/proibição/conflito/indisponibilidade.
Mensagens públicas não contêm stack trace, respostas privadas ou segredos. A aplicação
trata integração pendente sem afirmar sucesso. Fixar contratos aprovados aqui durante T01-T04.

## Autenticação — T02

Cookie `__Host-Reconexao`, Secure/HttpOnly/SameSite=Strict, caminho `/`, sem Domain,
oito horas sem renovação deslizante. Identidade, perfil e revogação conferidos no
banco a cada requisição; o navegador não escolhe perfil ou autor. Sem cadastro público.
Todos os POSTs abaixo validam cookie CSRF e header `X-CSRF-TOKEN`; obter token novo
por GET após mudar de identidade. O frontend mantém tokens somente em memória.

| Método/rota | Entrada / ator | Retorno e efeito |
|---|---|---|
| GET `/api/auth/csrf` | Público | 200 `{token}` e cookie CSRF; não concede autenticação |
| POST `/api/auth/login` | `{email,password}` | 200 `{id,email,role}`; substitui sessão anterior na transação; 401 genérico para credenciais/bloqueio |
| GET `/api/auth/session` | Sessão atual | 200 `{id,email,role}` próprios; 401 ausente/revogada; query/ID não muda o autor |
| POST `/api/auth/logout` | Sessão atual, sem dados de autor | 204; revoga no servidor, remove cookie; cookie antigo recebe 401 e não revoga sessão nova |
| POST `/api/auth/forgot-password` | `{email}` | 202 genérico; não revoga; não confirma conta ou entrega; adapter indisponível antes da consulta produz 503 para qualquer conta |
| POST `/api/auth/reset-password` | `{email,token,password}` | 204; senha/stamp/revogação atômicos; 400 genérico para token inválido/expirado/reusado ou senha recusada |
| GET `/api/admin/session` | Admin | 200 própria sessão; aluno 403, anônimo 401; prova de autorização T02, sem dados privados de terceiros |

Perfis `aluno` e `admin`, restritos no banco. Login, redefinição e logout serializam
por usuário (`SELECT FOR UPDATE`); dois logins deixam exatamente uma sessão válida;
dois resets com o mesmo token têm apenas um sucesso. Repetir reset válido falha,
sem efeito adicional. Cookie de sessão não é token de redefinição.

Política técnica: senha mínima 12 caracteres com maiúscula/minúscula/número/símbolo;
cinco falhas bloqueiam login por 15 minutos; login/recuperação/reset compartilham
limite local em memória de 20 pedidos por minuto por IP (429). Reset expira em 30
minutos. Corpo de erros públicos é genérico, sem conexão, token ou dados privados.
CSRF inválido retorna 400; indisponibilidade inesperada retorna erro genérico.
Respostas protegidas usam `no-store`; CSRF usa `no-cache, no-store`.

Adapter `Local` grava arquivos identificados `LOCAL_SIMULADO` fora do Git, somente
Development/Test. Falha posterior ao probe mantém 202 para não revelar existência
de conta; registra apenas aviso operacional genérico. 202 significa pedido recebido,
não entrega de e-mail. Produção rejeita `Local` na inicialização; sem adapter real,
recuperação retorna 503. Entrega/retry com fornecedor real pertence à T08.
Bootstrap e fixtures são comandos CLI explícitos, não endpoints. Google verificado
permanece T04 e nenhuma claim fictícia é emitida; gate inicial aguarda P03.

## Relatos privados — contrato T03

Implementado e validado localmente na T03; resultados em evidencias/T03_RELATOS.md.
Aluno autenticado pode enviar opcionalmente; somente admins consultam qualquer relato.
Sem histórico do aluno, pontos, resposta, edição/exclusão ou regra de retenção automática.
Gate inicial depende de P03; retenção com dados reais depende de P11. Não são gates
inventados nesta entrega.

| Método/rota | Ator/entrada | Resposta/efeito |
|---|---|---|
| POST `/api/relatos` | Aluno autenticado, `{text}` e header `X-CSRF-TOKEN` | 201 `{status:"received"}` após persistência; sem eco, ID ou URL de consulta para aluno |
| GET `/api/admin/relatos?limit=20&cursor=...` | Admin; limit de 1 a 50, cursor opcional | 200 `{items:[{id,author:{id,email},createdAt,text}],nextCursor}`; IDs de relato como strings; nextCursor null no final |

Autor vem da sessão e data/hora UTC do servidor. Campos adicionais de autor/data são
rejeitados com 400; não existe GET de histórico/detalhe para aluno. Anônimo recebe
401 nas rotas protegidas, aluno recebe 403 na consulta administrativa; admin não
envia relato pela rota de aluno. Sem métodos de edição/exclusão/resposta.
Erros de validação/CSRF/cursor são 400 genéricos sem texto/autor recebido; falha de
persistência retorna erro genérico sem corpo privado nos logs/mensagens.
Corpo JSON do POST limitado a 16 KiB; exceder ou enviar JSON malformado gera 400
genérico. Esse limite comporta 1.000 escalares inclusive com escapes Unicode.

Contagem: valores escalares Unicode (pontos de código válidos), não bytes nem unidades
UTF-16. Emoji simples conta 1; `e` + acento combinante conta 2; sequências de família
contam seus componentes. CRLF e CR viram LF antes de contar/salvar; sem trim ou NFC.
Texto deve ter 1 a 1.000 valores e algum caractere fora de Unicode White_Space.
Surrogates isolados e NUL são recusados. Frontend aplica a mesma política; não usa
maxlength UTF-16 que reduziria silenciosamente a capacidade de emojis.

Consulta ordenada por `createdAt DESC, id DESC`, com cursor do último registro lido
do PostgreSQL e devolvido na página; seek pelas duas chaves, sem offset/contagem total.
O cursor contém somente posição, sem texto/autor. Novos relatos mais recentes não
deslocam as páginas já percorridas; atualizar a lista reinicia a consulta. Um envio
confirmado é um relato independente, sem deduplicar textos iguais. O frontend impede
clique duplo enquanto o pedido está em andamento, sem prometer deduplicação de retry
de uma resposta perdida. Nenhum rascunho em localStorage.
Rascunho permanece só na memória da sessão/tela: erros de rede/validação/persistência
mantêm o texto; logout, perda de sessão, troca de usuário ou recarga desmontam o
formulário, sem restaurar dados para outro usuário. Relato enviado não retorna à UI
do aluno. Admin mostra instantes UTC convertidos para Brasília na tela.

## Google Forms — T04 local

Autoridade vigente 05/11: D27–D30. Não há conciliação retroativa nesta entrega,
consulta própria/edição ou substituição automática da conclusão válida. Respostas
e revisões permanecem disponíveis ao admin. O texto antigo de P03–P06 em propostas
históricas não altera este contrato.

Rotas exigem `Google:Enabled`; desabilitada retorna 503 após autorização de perfil.
Escritas exigem sessão/CSRF; callbacks validam state/nonce/PKCE/correlação Lax sem
depender do cookie principal Strict no retorno. Respostas privadas usam no-store.

| Método/rota | Ator/entrada | Retorno e efeito |
|---|---|---|
| POST `/api/google/link/start` | Aluno + CSRF, vazio | 200 `{authorizationUrl,attemptId}`; scope só OIDC, cookie correlação |
| POST `/api/admin/google/forms/start` | Admin + CSRF, vazio | 200 mesma estrutura; scopes Forms readonly/offline separados |
| GET `/api/google/link/callback` e `/api/admin/google/forms/callback` | Google via navegador; code/state/correlação | UI fixa com ID opaco; guarda candidata ou falha, sem efetivar vínculo |
| GET `/api/google/attempts/{id}` | Mesma sessão/usuário/perfil | 200 `{id,purpose,status,email,expiresAt}`; divergência 404 |
| POST `/api/google/attempts/{id}/confirm` | Mesma sessão + CSRF | 200 `{status:"confirmed"}` após lock/revalidação/consumo; indisponível/conflito 409 |
| GET `/api/google/link` | Aluno | 200 `{linked,email,linkedAt}` próprios |
| GET `/api/admin/google/forms/status` | Admin | 200 `{status,authorizedAt}`, sem tokens |
| GET `/api/admin/google/forms/catalog` | Admin | 200 `{items:[{id,formId,activityId,version,kind,dayDate,status,lastSyncAt,lastCompleteScanAt,lastError}]}` |
| POST `/api/admin/google/forms/catalog` | Admin + CSRF; `{formId,activityId,version,kind,dayDate,operatorConfirmed}` | 201 `{id,status}`; kind proof/common/day/initial/followup; day exige data e demais tipos não aceitam dayDate; inválido 400/duplicado ou conflito de tipo/inicial 409 |
| POST `/api/admin/google/forms/catalog/{id}/sync` | Admin + CSRF | 200 `{status,imported,revised,unchanged,pending}`; status pode ser falha/quarentena, 200 não prova sucesso |
| GET `/api/admin/google/forms/catalog/{id}/responses?limit=20&after=...` | Admin; até 50 itens | 200 `{items:[{id,responseId,state,associatedUserId,author,createdAt,submittedAt,receivedAt,response}],nextCursor}`; IDs/cursor internos strings; author local ou null |
| POST `/api/admin/google/forms/revoke` | Admin + CSRF; `{confirmProjectRevocation:true}` | 204 após revogar/apagar tokens; false 400; grant pode afetar outros clientes do mesmo projeto |

Importação interna pelo worker/consulta admin. Unicidade por formId/responseId,
revisões timestamp/hash; sem autoria retroativa por e-mail atual, sem pontos.
Conteúdo/candidatas/tokens cifrados no vault DPAPI local. Mudança de coleta/estrutura
põe Form em quarentena; respostas antigas/sem vínculo/editadas/incompletas ficam
pendentes. Falha de página reverte toda a varredura, sem avançar watermark ou cursor
durável por página. Classificação técnica não autoriza conciliação ou substituição.

D29/D30 agora resolvem a política desta versão: uma conclusão por aluno/atividade,
extras preservadas sem substituir a válida; anteriores ao vínculo permanecem
pendentes, sem conciliação. A classificação técnica não cria benefício/pontos.

Observação divergente com timestamp anterior ao payload atual também é preservada
como revisão cifrada única: não substitui payload/hash/timestamp atuais, não recua
watermark e remove associação automática para edited_policy_pending. Nova revisão
observada soma revised/pending; repetição da mesma revisão soma unchanged, sem
nova linha/auditoria. Esses contadores descrevem o ciclo, não o total de pendências.

## Entrada e questionários do aluno — D27–D30

Antes de uma conclusão inicial válida, servidor permite somente conta/vínculo
Google/inicial/ajuda/logout/regularização ao aluno. Demais endpoints de aluno
protegidos retornam 403 initial_required. Rotas técnicas públicas e autenticação
continuam operacionais; admin mantém permissões sem ignorar restrições de perfil.
Sem initial cadastrado, estado fechado e explícito; proof não libera entrada.

| Método/rota | Ator | Retorno/efeito |
|---|---|---|
| GET `/api/student/entry` | Aluno autenticado | `{initialCompleted,status,initial,followUps}`; somente metadados, sem respostas/histórico próprio |
| GET `/api/student/forms/{id}/open` | Aluno autenticado | Revalida tipo, versão/atividade, vínculo e elegibilidade; 200 `{formUrl}` somente quando permitido, nunca cria conclusão por abertura |
| GET `/api/student/help` e `/api/student/access` | Aluno autenticado | Orientação disponível antes do inicial; não implementa checkout ou concede acesso comercial |

initial é null ou `{activityId,registrationId,version,available,formUrl}`;
followUps contém esses campos e `{availableAt,completed,reason?}`. status:
initial_not_configured / initial_required / completed. formUrl só é retornada
quando elegível e deve ser uma URL HTTPS válida de resposta Google Forms.
Indisponibilidade/bloqueio não fornece respostas privadas. Não há rota própria
de consulta/edição/exclusão de respostas ou conciliação ao aluno/admin nesta entrega.

Catálogo adiciona kinds initial/followup; common/proof/day continuam distintos.
Inicial é uma atividade lógica única com versões; kind de uma atividade não muda
silenciosamente. Acompanhamentos são atividades distintas cadastradas explicitamente,
sem geração de recorrência. O catálogo da prova existente não é convertido em inicial.

Conclusão persistida é única por usuário/atividade e referencia a revisão original
aceita/versão/envio; sync concorrente/reenvio/nova versão não substitui esse fato.
Resposta verificada pode identificar autor mas continuar inelegível (before_initial
ou followup_not_available); não cria conclusão ou pontos. Anteriores ao vínculo
continuam pendentes/sem reassociação ao vincular depois. Sem backfill das importações
históricas para gerar conclusão nesta migração.

P04: calcular envio válido inicial em America/Sao_Paulo +30 dias de calendário
preservando hora local e reconverter para instante. Abertura e instante de envio
do acompanhamento devem respeitar a fronteira; importar depois não valida envio
antecipado. Não definir como 720h. P23 mantém atraso/recorrência não aprovados;
P24 isola horário local sem instante único em transição excepcional, sem deslocar
hora ou escolher offset silenciosamente.

## Validade e renovação


Verificar validade no servidor em todos os acessos protegidos; ao vencer, bloquear conteúdos e manter caminho de renovação. Checkout deve distinguir compra inicial/renovação e validar confirmação idempotente. Agendar avisos persistentes 60 dias antes e no vencimento por e-mail e plataforma, com retry, reconciliação e alertas. Não depender de visita do aluno para enviar. Guardar preço do pedido e períodos anteriores. P19–P22 bloqueiam os comportamentos ainda indefinidos.

## Saldo, Day e indicadores

- `GET /api/pontos/meus` exige perfil aluno e conclusão inicial. Responde
  `{balance,target,recent}`, com saldo completo, meta de 200 e até 20 entradas
  `{id,label,points,grantedAt}` ordenadas por concessão/ID decrescentes. A identidade
  vem da sessão. A resposta informa a meta de pontos. A autorização de conteúdo
  do Reconexão II é uma política separada ainda pendente.
- `GET /api/student/entry` inclui `day` nulo ou `{date,completed,forms}`. A data
  é ISO (dia local de Brasília). `forms` usa o formato de `initial` e versões
  ativas mais recentes. A abertura usa a rota `/open` para revalidar data,
  vínculo e conclusão existente.
- `GET /api/admin/dashboard` exige perfil administrador e devolve
  `{students,initialCompleted,pointsTargetReached,activeAccess,withoutRecentPoints,latestMeeting}`.
  As contagens abrangem contas de aluno. `withoutRecentPoints` conta alunos sem
  lançamento no ledger no intervalo `(agora − 30 dias, agora]`, incluindo alunos
  que nunca pontuaram. A referência é o horário de registro do lançamento no
  servidor. O indicador mede pontuação registrada. `latestMeeting` informa
  título, início e cliques da última reunião publicada, ou `null`.
- Ambos os novos endpoints retornam 401 sem sessão e 403 para perfil não autorizado.
  O saldo também aplica o gate de entrada no servidor.

## Catálogo e operação

| Rota | Perfil | Contrato |
|---|---|---|
| GET `/api/admin/catalog`, POST `/api/admin/catalog/{modules,lessons,materials}` | Admin | Consulta e gravação de módulos, aulas e PDFs; POST devolve ID. |
| GET `/api/student/catalog` e GET `/api/student/catalog/materials/{id}/download` | Aluno | Vigência e nível no servidor; a entrega do PDF revalida toda a cadeia de publicação. |
| GET/POST `/api/admin/classes`, POST `/api/admin/classes/{id}/allocate`, GET `/api/admin/classes/{id}/enrollments` | Admin | Gerencia vagas, aloca pelo e-mail e consulta a lista paginada (`page` a partir de zero). |
| GET `/api/student/classes` | Aluno | Alocações do aluno da sessão, com vigência. |
| GET `/api/admin/events`, POST `/api/admin/events/{meetings,notices}` | Admin | Edita reuniões e avisos. Avisos automáticos acompanham alteração de estado e janela. |
| GET `/api/student/events`, POST `/api/student/events/meetings/{id}/join` | Aluno | Lista sem links privados. POST revalida janela, turma e vigência e retorna `joinUrl` no sucesso. |
| GET `/api/admin/ranking?page=0` | Admin | Até 50 saldos acumulados por página e `hasNext`. Ordenação estável sem posição para empates. |
| GET `/api/student/learning/access` | Aluno | Vigência, nível liberado, aviso e preço informado quando configurado. Disponível antes do inicial e após o vencimento. |
| GET `/api/admin/learning/access?email=...`, POST `/api/admin/learning/access/manual` | Admin | Concessões e gravação auditada com `requestId` UUID e motivo. |
| GET/POST `/api/admin/renewal-price`; GET `/api/admin/payments?email=...` | Admin | Preço em centavos e leitura de pedidos existentes. O navegador não confirma cobranças. |
| POST `/api/admin/videos`; GET `/api/student/videos/{id}` e `/{id}/media`; POST `/{id}/{playback,observe}` | Admin para cadastro; aluno para reprodução | Adaptador MP4 só em Development. Cada leitura revalida elegibilidade. Progresso usa intervalos e sequência de reprodução. |

Mutações exigem CSRF. Alunos com conta autenticada e sem conclusão inicial
continuam sujeitos ao gate existente. A API de entrada acrescenta `exercises`
para Forms comuns na versão ativa. A rota `/open` revalida vigência, inicial e vínculo.
## Consulta administrativa de vencimentos

`GET /api/admin/learning/access/expirations?page=1` exige sessão de administrador.
A página contém até 50 entradas em `items`, com `email`, `endsAt` e `expired`.
`hasMore` indica se há outra página. Considera a maior vigência já iniciada e
não revogada por aluno e os avisos devidos segundo o calendário de Brasília.
A consulta não dispara e-mail. A página inicial é 1.

O painel administrativo usa também `GET /api/admin/dashboard`. Os campos
`lastLoginAtLeast30DaysAgo` e `unknownLastLogin` contam, respectivamente,
alunos cuja última autenticação ocorreu há pelo menos 30 dias e alunos cuja
última autenticação não foi observada. Cada conta entra em no máximo um desses grupos.

Na comunidade, `GET /api/admin/community` consulta o convite e
`POST /api/admin/community` salva `inviteUrl`. Uma string vazia remove o convite.
`POST /api/student/community/open` retorna `inviteUrl` ao aluno elegível e
registra o primeiro clique quando existe um destino. As duas escritas exigem CSRF.

A consulta administrativa `GET /api/admin/payments?email=...` inclui `requiresAccountReview` para compra inicial confirmada cujo e-mail já está cadastrado e cujo acesso ainda não foi concedido. `GET /api/admin/notifications` retorna `retries` com até 20 itens ordenados por próxima tentativa, contendo apenas `id`, `kind`, `attempts` e `nextAttemptAt`.

## D32 — API de formulários nativos

Autorização de sessão/perfil no backend, respostas `no-store`, CSRF em todos os POSTs e limite de corpo de 512 KiB. Ator/identidade e pontuação nunca vêm do payload. `NativeForms:Enabled=false` suspende o módulo sem apagar dados. Publicação sintética é recusada fora de Test e exige opção `NativeForms:AllowSyntheticPublication=true` no Test. Google OAuth não é requisito para estas rotas.

| Método/rota | Contrato e efeito |
|---|---|
| GET `/api/admin/native-forms?page=0` | Admin, até 50 versões por página e `hasMore`; conteúdo original e revisão |
| POST `/api/admin/native-forms` | Admin cria rascunho: `{activityId,kind,content,dayDate?,moduleId?,lessonId?,opensAt?,closesAt?}` |
| GET `/api/admin/native-forms/{id}` | Admin consulta a versão original |
| POST `/api/admin/native-forms/{id}/save` | Mesmo conteúdo mais `revision`; somente rascunho, atividade/tipo imutáveis |
| POST `.../{id}/{publish,archive,duplicate,new-version,delete}` | `{revision}`; publicação validada; exclusão somente rascunho sem histórico, duplicação inicial orienta nova versão |
| POST `.../{id}/simulate` | `{revision,answers}`; valida/calcula sem resposta oficial, conclusão ou pontos |
| GET `.../{id}/responses?page=0` | Admin consulta até 50 respostas finais e resultados, `hasMore` |
| GET `.../{id}/export` | Admin recebe CSV UTF-8 protegido contra fórmulas, ação auditada |
| GET `/api/student/native-forms` | Aluno, metadados de instrumentos disponíveis/concluídos; pré-inicial somente categoria inicial |
| GET `/api/student/native-forms/{id}` | Revalida elegibilidade; lê somente rascunho próprio, versão iniciada e metadados de conclusão; não retorna respostas brutas definitivas |
| POST `.../{id}/{draft,submit}` | `{revision,answers:Record<string,string[]>}`; revisão do preenchimento, inicialmente zero; envio final atômico e replay idempotente |
| GET `/api/student/native-forms/results` | Próprios resultados 3FM históricos; nunca respostas de outro aluno |

`kind`: initial/followup/day/threefm/common. `content`: título, descrição, flag sintético, questões ordenadas e opcionais dimensões/devolutivas. Questão: `{id,title,type,required,options,min?,max?,dimension?,pillar?,weight,reverse}`. Opção: `{id,label,value?}`; valores e pesos só administrativos. Tipos short/long/single/multiple/boolean/scale. Respostas usam IDs de opções; booleano usa true/false textuais e escala usa decimal em formato invariável. Resultado e pontos são calculados exclusivamente no servidor. Respostas finais e versão publicada imutáveis; conflitos de revisão retornam 409. Calendário/janela/acesso são revalidados em cada operação. A consulta administrativa não autoriza edição das respostas.

`/api/student/entry` acrescenta `nativeInitial` nulo ou `{id,title,available}`, sem depender de Google. A Home aceita inicial exclusivamente nativo e a abertura revalida o servidor. `/api/student/catalog` acrescenta `nativeExercises` com `{id,activityId,moduleId,lessonId,completed}` conforme publicação, janela e nível. Listas nativas e resultados próprios usam `page=0` e `hasMore`,50 por página. `Google:FormsEnabled=false` pausa operações Forms e mantém vínculo OIDC/histórico; padrão true, sem revogação automática.
