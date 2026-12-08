# T04 — implementação local e operação da prova

Autoridade posterior vigente: D27–D30 e [execução P03–P06](T04_P03_P06_EXECUCAO.md).
Tipos initial/followup e gate/conclusão única implementados/validados localmente; proof atual não
se torna inicial. P04 usa calendário Brasília, não definição720h; aluno sem
consulta própria/edição; nenhuma conciliação retroativa nesta entrega. P23/P24
permanecem isoladas. Instruções históricas divergentes abaixo não são regras vigentes.

Resultado atual em 04/11: prova positiva A e deduplicação reais passaram; ver
[evidência](evidencias/T04_PROVA_POSITIVA.md). Restante da integração pendente.
Na importação, contraste bruto de precisão 0/3→6/9 dígitos é compatível somente
no mesmo milissegundo e criação <= envio; timestamps originais e gates preservados.
Reavaliação automática restrita a pendência técnica sem autor, hash igual e uma
revisão. Não é regra de aceitação de edições nem garantia Google de truncamento;
edição não observada permanece limitação operacional/P05. Conteúdo ou revisões
alterados continuam pendentes. Orientações abaixo incluem histórico de 02/11;
não repetir configuração já comprovada para continuar os cenários restantes.

Atualização: 02/11/2026. Implementação local validada; etapa real de autorização
proprietária, estrutura e baseline vazio comprovada parcialmente. Associação A/B e
demais critérios reais pendentes. Este documento descreve o código, diferentemente do plano
histórico [T04_FORMS_PROVA](T04_FORMS_PROVA.md). Resultados e bloqueios reais em
[T04_IMPLEMENTACAO](evidencias/T04_IMPLEMENTACAO.md). T04 não concluída/aceita.

## Componentes e limites

- `GoogleModels.cs`: tentativas, vínculos, autorização proprietária, catálogo,
  respostas/revisões e auditoria. Modelo EF aditivo no contexto existente.
- `GoogleIntegration.cs`: endpoints, separação aluno/admin, CSRF, correlação de
  navegador, callback candidato, confirmação de vínculo, cadastro e consultas.
- `GoogleTransport.cs`: troca/refresh/revogação OAuth, validação JWT RSA/JWKS,
  HTTP autenticado Forms, backoff limitado e vault Google separado.
- `GoogleFormsImporter.cs`: snapshots, paginação, associação conservadora,
  deduplicação, revisões, quarentena e worker interno.
- `GooglePanel.tsx`: vínculo do aluno, autorização proprietária, confirmação
  explícita, catálogo de prova, consulta e respostas administrativas. Não confirma
  envio pelo retorno ao site. Conteúdo é renderizado como texto pelo React.
- `scripts/google-local.mjs`: validação sanitizada e descoberta dos JSONs locais
  pelos callbacks. `local.mjs api-google` habilita explicitamente a integração.

Sem pacote novo, webhook público, túnel, Google Sheets/Drive/PubSub, pontuação,
fórmula 3FM, pagamentos ou gate P03/P04 presumido. A implementação de vault está
delimitada ao Windows local, com produção não homologada.

## OAuth implementado

POST de início exige sessão local/perfil correto, CSRF e rate limit. Aluno solicita
somente `openid email`; proprietária solicita também Forms body/responses readonly
e acesso offline. Não usa `include_granted_scopes=true`. Dois clientes distintos
não isolam o grant Google do mesmo projeto: revogar pode afetar outros clientes
desse projeto para a mesma conta. A UI exige ciência explícita antes da revogação.

Tentativa tem state/nonce/PKCE S256 e é vinculada à sessão local. Cookie de correlação
`__Host-ReconexaoGoogle-<tentativa>` é Secure/HttpOnly/SameSite=Lax/Path=/, com segredo
aleatório distinto do state, hash e comparação fixa no callback. É removido após uso.
Isso impede que apenas copiar a URL a outro navegador seja suficiente para vincular
a conta de outra pessoa. Cookie principal e antiforgery T02 continuam Strict.

Callback valida propósito, state/correlação/expiração/uso único; troca código no
servidor; valida assinatura RS256, issuer normalizado, audience/azp, nonce,
expiração e e-mail verificado. JWKS é cacheado com renovação controlada. Para esta
prova, aceita Gmail; outras políticas de identidade continuam P06. Callback guarda
candidata e retorna a endereço fixo `https://localhost:5173/?googleAttempt=<id>`;
não cria vínculo automaticamente. Referrer-Policy no-referrer no callback.

UI mostra a conta candidata. POST de confirmação exige CSRF, mesma sessão/perfil e
tentativa; revalida sessão/stamp sob lock da linha do usuário, serializando com
login/logout/reset. Consumo é atômico. Conflitos não trocam vínculo silenciosamente.
Não há login Google substituindo Identity nem acesso comercial concedido no vínculo.
Tentativa expira dez minutos após o início da autorização. UI mostra o horário de
expiração em Brasília e remove confirmação vencida. Se o backend responder 409
`attempt_unavailable`, explica expiração/reuso e pede nova autorização; não tratar
esse caso como decisão de política P06 nem reaproveitar tentativa expirada.

## Persistência, consulta e recuperação

Migrações aditivas:
`20261102162303_GoogleFormsIntegration` e
`20261102162610_GoogleOAuthCorrelation`. Aplicar pelo procedimento local depois de
validadas em test, sem limpar dados ou volume dev. Não há migration no startup.

Tokens, candidatos e conteúdo importado são cifrados pelo vault Google, com keyring
separado e chaves protegidas por DPAPI do usuário Windows. Chaves T02 preservadas.
Credenciais OAuth originais continuam em JSON ignorado; controle de acesso ao
diretório continua necessário. Não copiar dados/secrets para docs, logs ou frontend.

Cadastro exige Form ID de edição, atividade lógica, versão, tipo e confirmação
operacional. API confere snapshot, coleta VERIFIED e estrutura suportada. Flags
de edição, resumo e limite de uma resposta não são expostas pelo recurso FormSettings;
atestado humano é evidência separada e nunca fica pré-selecionado na UI.
O importador inicial recusa itens que não sejam perguntas simples, uploads,
grades/linhas e desvios de seção/ramificações. `proof` e `day` exigem exatamente
cinco perguntas obrigatórias. Não prometer compatibilidade com qualquer Form;
ampliar estruturas exige novo contrato/testes, sem reinterpretar snapshot antigo.

Worker verifica devidos a cada 30 segundos, até dez Forms por lote, um de cada vez;
agenda de cada Form é de cinco minutos e reconciliação completa diária. Há consulta
manual admin. Cada varredura valida snapshot antes/depois, percorre todas as páginas,
sem assumir ordem, usa filtro sobreposto quando incremental e só avança watermark
ao fim. Transação abrange a varredura inteira: falha causa rollback e repetição,
sem cursor incremental durável por página. Reservar capacidade para backlog e
retries; não prometer escala/latência ilimitadas ou operação quando computador parado.

Unicidade da resposta é por formulário cadastrado/responseId; cada formId só pode
ser cadastrado uma vez, com atividade/versão única. Revisões observadas são preservadas
por timestamp/hash. Conteúdo igual não duplica importação; edição não gera conclusão
automática. Respostas sem associação confiável continuam importadas e pendentes.
Não há ledger/pontos nesta entrega.

Observação de conteúdo divergente mais antiga é guardada em revisão cifrada
deduplicada sem substituir payload/hash/timestamp atuais ou recuar watermark;
autor é retirado e estado fica edited_policy_pending. Não equivale a aprovar
edição/definir resposta vigente P05. Procedimentos restantes e fronteiras de prova
local/Google em [T04_CENARIOS_RESTANTES](T04_CENARIOS_RESTANTES.md).

Associação exige Gmail coletado em VERIFIED, vínculo OIDC confirmado e resposta
posterior ao cadastro e ao vínculo. Instantes de criação/submissão/recepção são
distintos. Respostas antigas, editadas, incompletas, fora do dia ou ambíguas ficam
pendentes. Não reatribuir retroativamente só por e-mail atual. Mudança de snapshot
gera quarentena; versão nova usa novo Form ID. Alteração temporária da coleta entre
consultas que volte ao mesmo snapshot permanece limite de confiança na operadora.

403/404/rede/429/5xx têm falhas tratadas e retries limitados. Token expirado é
renovado sob lock; grant revogado exige reautorização. Falha de varredura preserva
histórico e registra estado operacional sem corpo privado em logs. Revogação apaga
tokens locais, preservando identidade proprietária necessária à reautorização da
mesma conta. Troca de proprietária e troca de vínculo aguardam política P06.

## Configuração e execução local

Arquivos em `local-data/google-forms-prova/`, ignorados pelo Git. Podem manter os
nomes originais de download do Google: o launcher identifica cada JSON Web pelo
callback exato, valida projeto `reconexao-t04-teste`, campos/endpoints e ignore,
rejeita duplicatas/clientes iguais/arquivos fora do diretório canônico. Não imprime
Client IDs/secrets/nomes de download. Arquivos sem objeto Web não são credenciais.

Callbacks registrados e implementados:

- `https://localhost:5001/api/google/link/callback`
- `https://localhost:5001/api/admin/google/forms/callback`

UI em `https://localhost:5173`, com proxy HTTPS validado para API. O callback chega
pelo navegador; não requer endpoint público. `Google__UiOrigin` não é configuração
consumida: o retorno está fixado ao endereço local nesta entrega.

Antes da prova, com API anterior parada e Docker existente disponível:

```powershell
node scripts/google-local.mjs
dotnet build Reconexao.slnx --no-restore
node scripts/local.mjs test-db-up
node scripts/local.mjs test
npm.cmd --prefix src/frontend run build
node scripts/local.mjs db-start
node scripts/local.mjs migrate
node scripts/local.mjs auth-demo
```

Em terminais separados:

```powershell
node scripts/local.mjs api-google
```

```powershell
npm.cmd --prefix src/frontend run dev
```

`api` e `api-test` definem Google explicitamente desabilitado; `api-google` habilita
somente Development/dev persistente e passa caminhos no ambiente, sem valores em
argv. Keyring Google local em `local-data/google-forms-prova/keys-dev`, separado de
test e das chaves T02. Não apagar keys/JSONs para corrigir autorização. Mudança de
conta Windows/máquina afeta DPAPI e exige procedimento de recuperação próprio.

## Sequência humana da prova

Identificação estável desta prova: **`t04-forms-prova`**, versão **1**, tipo **proof**.
O `ActivityId` atual é uma chave lógica textual no próprio registro de integração,
não uma FK para entidade de atividade pedagógica. Não existe cadastro prévio de
atividade exigido por esta T04. O POST de catálogo cria o registro com essa chave,
Form ID de edição e versão, após validar a configuração Google. Não usar ID de
aluno, e-mail, client ID OAuth ou ID de resposta nesse campo. Para nova versão da
mesma prova, preservar a chave e usar novo Form ID/versão; não alterar o formulário
respondido nem atribuir respostas pelo texto dessa chave.

A unicidade do Form ID e do par ActivityId/Version é protegida no banco. Respostas
referenciam o registro de integração e responseId; a associação ao aluno depende
do vínculo Google verificado, não de ActivityId digitado. Essa chave técnica de
prova não cria conteúdo publicado, acesso comercial ou pontuação T05.

1. Admin local entra, clica Autorizar conta proprietária e escolhe a conta Google
   proprietária de teste. Conferir projeto/escopos no consentimento. Não enviar
   senhas, códigos ou tokens no chat.
2. Ao retornar, conferir e-mail candidato e clicar Confirmar conta Google. Relatar
   somente sucesso/falha sanitizada; o backend então comprova autorização real.
3. Antes de enviar qualquer resposta, cadastrar o Form de prova com identificação
   `t04-forms-prova`, versão 1 e atestar flags conferidas manualmente. Consultar agora e
   verificar baseline vazio; isso comprova a contagem pela API separadamente.
4. Em sessões locais separadas, alunos A e B vinculam suas respectivas contas Google
   de teste, conferindo candidata antes de confirmar. Não usar proprietária como
   substituta das respondentes. Usuário deve ser orientado em cada troca de conta.
5. Somente após orientação/autorização de envio, A/B respondem conteúdo fictício.
   Importador deve associar corretamente, sem efeito de retorno visual. Repetir
   consulta, reiniciar leitor e testar paginação/pendências conforme plano.
6. Testes de revogação, edição de cópia e Day exigem procedimento separado. Não
   alterar formulário principal para testar versão nem declarar C13/C15 atendidos
   por esta prova básica. C11 integral depende de T05 e P03–P06 seguem abertas.

External/Testing e refresh token Forms com sete dias exigem nova autorização quando
expirar. Implementação local não é aprovação de publicação, verificação OAuth de
produção, SLA, retenção real/P11 ou aceite de T04.
