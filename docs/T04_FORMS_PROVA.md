# T04 — preparação da prova Google Forms

Documento histórico da preparação de 01/11/2026. A implementação autorizada em
02/11/2026 está descrita em [T04_FORMS_EXECUCAO](T04_FORMS_EXECUCAO.md); resultados
reais em [T04_IMPLEMENTACAO](evidencias/T04_IMPLEMENTACAO.md). Não aplicar as
restrições da preparação como cancelamento da autorização posterior.

Data: 01/11/2026. Estado: PREPARAÇÃO DOCUMENTAL; integração NÃO IMPLEMENTADA,
prova real NÃO EXECUTADA, sem VALIDADO_INTEGRACAO ou ACEITO. Esta execução termina
no plano. Não altera contas Google, endpoints, banco, T05, pontos ou fórmula 3FM.
Base: main limpa em `56d4d92d6cebe2e53a42734e2f24f3acd3972e50`, merge da T03;
branch `task/t04-forms-prova`. Propostas abaixo não resolvem P03–P06.

## Recomendação e comparação

Recomenda-se provar primeiro **consulta periódica autenticada à Forms API v1**, com
autorização da conta proprietária de teste e vínculo OIDC separado para o aluno.
Permite recuperar respostas enquanto a aplicação estava desligada, centralizar
formulários e trabalhar em localhost sem webhook público. É proposta para a prova,
não homologação do fornecedor nem autorização de acesso a formulários reais.

| Aspecto | Apps Script com gatilho de envio | Forms API com consulta/reconciliação |
|---|---|---|
| Respondente | Coleta verificada no Forms; gatilho executa como seu criador, não como aluno | `respondentEmail` com configuração `VERIFIED`; resposta não fornece `sub` OIDC |
| Posse da conta vinculada | Exige OIDC independente; campo preenchido não autentica | Mesmo requisito; login do aluno não autoriza ler Forms |
| Conta proprietária | Autoriza script e acesso aos Forms; gestão de gatilhos e proprietário | Consente scopes de estrutura/respostas e mantém acesso aos Forms cadastrados |
| Todas respostas | Evento isolado não recupera perdas; precisa varredura de reconciliação | Listagem paginada por formulário, carga inicial e varreduras posteriores |
| Falhas/deduplicação | Assinatura, replay, retry persistente e reconciliação adicionais | Retentativa, checkpoint persistente e unicidade no banco; sem entrega exatamente uma vez |
| Versões | Evento não é arquivo histórico do esquema | API também não substitui snapshot imutável local das questões |
| Muitos Forms | Gatilhos por Form acumulam limite e manutenção | Catálogo central e agenda por prioridade; cada página consome cota |
| Local | Envio Google→backend exige HTTPS público alcançável; localhost não serve | Saída HTTPS para Google; callback OAuth chega pelo navegador em localhost |
| Day | Pode abrir/fechar Form; gatilho temporal não garante instante exato | Leitura não restringe envio; controles de publicação/aceitação no Google são separados |

Apps Script permanece alternativa caso a prova revele necessidade concreta. Um
script central com varredura reduz gatilhos, mas conserva cotas de execução e precisa
de armazenamento durável. Push da Forms API usa Cloud Pub/Sub e renovação de watches;
é alternativa futura, dispensável nesta prova e sem contratação/configuração agora.
[Gatilhos oficiais](https://developers.google.com/apps-script/guides/triggers/installable),
[notificações Forms](https://developers.google.com/workspace/forms/api/guides/push-notifications).

## Identidade e fronteira de confiança

OIDC prova posse da conta Google no momento do vínculo. Validar assinatura/chaves,
issuer, audience, expiração, nonce e `email_verified` no backend; identidade durável
é `(issuer, sub)`. Não vincular por igualdade entre e-mail local e e-mail Google.
O aluno deve estar autenticado no Reconexão antes de iniciar e confirmar o vínculo.
[OIDC](https://developers.google.com/identity/openid-connect/openid-connect).

Forms expõe e-mail do respondente, IDs, respostas e instantes, sem `sub` nem versão
histórica do esquema. A associação proposta exige configuração `VERIFIED`
comprovada e e-mail consistente com vínculo OIDC verificado. `RESPONDER_INPUT`,
pergunta de e-mail, ID pré-preenchido, conta ativa no navegador e retorno à plataforma
não substituem essa cadeia. Configuração atual sozinha não prova qual coleta estava
ativa numa resposta antiga: mudanças/intervalos sem evidência entram em quarentena.
Limite de confiança: a proprietária é operadora privilegiada no Google. Uma troca
VERIFIED → RESPONDER_INPUT → VERIFIED entre consultas pode deixar o mesmo snapshot
final; polling/hash não detecta nem comprova esse intervalo. Exigir operação controlada,
registro de mudanças e suspensão da associação diante de incidente conhecido; não
prometer resistência a proprietária maliciosa nem aceitar respostas legadas apenas
porque o Form atual está VERIFIED. Essa limitação deve integrar a decisão P06.
[Resposta da API](https://developers.google.com/workspace/forms/api/reference/rest/v1/forms.responses),
[configuração Forms](https://developers.google.com/workspace/forms/api/reference/rest/v1/forms).

Para a prova, usar contas Gmail exclusivas de teste. Contas Google com endereço de
terceiros, mudança de e-mail, aliases, colisão ou troca de vínculo exigem política
P06 e prova adicional; não associar automaticamente nem normalizar removendo pontos
ou sufixos. Google alerta que pode não ser autoridade atual de e-mail de terceiros
mesmo com `email_verified`. Nunca transferir respostas antigas ao novo vínculo.
[Verificação no backend](https://developers.google.com/identity/sign-in/web/backend-auth).

## Configuração que Arthur fará

Nada destes passos foi executado nesta preparação. Fazer apenas no ambiente Google
de teste, com respostas fictícias. Nenhuma senha, secret, token ou JSON de credencial
deve ser enviado no chat. É possível preparar projeto/Forms agora; a autorização pelo
aplicativo aguarda implementação futura dos callbacks e do leitor da prova.

1. Separar uma conta Google proprietária de teste e duas contas respondentes A/B
   (Gmail de teste), em perfis de navegador separados. A segunda conta é necessária
   aos testes negativos; não usar dados de alunos nem a conta proprietária como única
   prova de respondente. Os e-mails locais `example.test` não são contas Google.
2. Na [Google Cloud Console](https://console.cloud.google.com/), selecionar/criar
   projeto exclusivo `Reconexao Forms Prova`, sem ativar faturamento ou recursos pagos.
   Habilitar **Google Forms API** em APIs e serviços → Biblioteca.
3. Em Google Auth Platform (ou tela de consentimento OAuth), preencher identificação
   de teste e contato, escolher audiência External para contas pessoais e manter
   **Testing**. Adicionar proprietária e respondentes em Test users. Internal só serve
   a organização Workspace compatível. Se política organizacional impedir, registrar
   bloqueio; não ampliar permissões da organização como atalho.
4. Criar dois clientes OAuth do tipo **Web application**: `Reconexao Google Vinculo
   Local` e `Reconexao Forms Proprietario Local`. Cadastrar os redirect URIs exatos
   da tabela abaixo, sem wildcard. Baixar os JSONs somente para a pasta local ignorada.
   O fluxo proposto é servidor; não requer JavaScript origin. Se um fluxo GIS no
   navegador for escolhido depois, revisar necessidade de origin explicitamente.
5. Configurar Data Access com os scopes mínimos da tabela. O consentimento do
   proprietário é separado; aluno não deve autorizar leitura de Forms. Aplicativo
   em Testing não é configuração de produção; verificar avisos/escopos e restrições.
6. No [Google Forms](https://forms.google.com/), pela conta proprietária, criar
   `Reconexao T04 — Ficticio v1`: cinco perguntas simples obrigatórias, sem upload,
   sem dados sensíveis. Exemplo: escolhas de cores, objetos e números fictícios.
   Em Configurações → Respostas → Coletar endereços de e-mail, escolher
   **Verificado/Verified**, nunca entrada do respondente. Desabilitar edição após
   envio e resumo público de respostas. Não publicar respostas de outras pessoas.
7. Publicar somente o Form de teste para as contas respondentes admitidas pela
   configuração Google. Responder não exige conceder edição. Não compartilhar
   planilha de respostas; Sheets é desnecessário. Guardar `formId` da URL de edição
   e `responderUri`/link de resposta separadamente; não confundir IDs dessas URLs.
   Registrar esses metadados localmente junto a tipo, atividade e versão de teste.
8. Criar cópia `v2` para testar nova versão; manter v1 intacta. Criar cópia negativa
   com coleta digitada e cópia Day com cinco perguntas e data de teste. Manter Day
   sem aceitar respostas antes de sua data. Nenhuma dessas cópias vale atividade real.
9. Para a cópia Day, conferir **Published/Publicado → Accepting responses/Aceitando
   respostas → Set close date or response limit/Definir data de encerramento ou
   limite**. Programar encerramento para 00:00 do dia seguinte em Brasília, verificar
   fuso exibido e equivalência UTC. Não usar limite de quantidade como limite de dia.
   Manter fechado antes da abertura; abertura deve ocorrer somente na data válida,
   manualmente na prova ou por controle futuramente validado.
10. Guardar configuração como indicado abaixo. Na próxima execução autorizada,
    implementar leitor/callbacks mínimos, iniciar serviços locais pelo procedimento
    existente e então consentir pelos dois fluxos no navegador. Não usar Playground
    com token colado no chat, token em argv ou cliente de produção.

O fechamento nativo por data/hora foi anunciado em janeiro de 2026 para contas
pessoais e Workspace. Isso torna viável investigar fechamento sem script; não prova
abertura agendada, exatidão temporal, fuso nem comportamento de aba já aberta.
[Anúncio oficial](https://workspaceupdates.googleblog.com/2026/01/forms-stop-collecting-responses.html),
[passos oficiais](https://support.google.com/docs/answer/139706?hl=en).

## APIs, permissões, credenciais e endereços mínimos

Rotas propostas reservadas para a próxima etapa; **não existem nesta preparação**.
Não abrir túnel nem publicar endpoint. OAuth redireciona o navegador do usuário;
isso difere de callback servidor→servidor de Apps Script.

| Finalidade | API/scopes | Credenciais e callback proposto |
|---|---|---|
| Vínculo do aluno | Google OIDC; `openid email` (sem `profile` obrigatório) | Cliente Web de vínculo e secret servidor; `https://localhost:5001/api/google/link/callback` |
| Leitura da proprietária | Forms API; `https://www.googleapis.com/auth/forms.body.readonly` e `https://www.googleapis.com/auth/forms.responses.readonly` | Cliente Web proprietário, secret e refresh token offline; `https://localhost:5001/api/admin/google/forms/callback` |
| Confirmar identidade da proprietária autorizada | `openid email` no consentimento proprietário | Mesmo cliente proprietário; validar `sub` e scopes concedidos |
| UI local | Nenhuma API Google no frontend | `https://localhost:5173`; retorno fixo local, sem tokens na URL |
| Teste opcional de abrir/fechar pela API | `https://www.googleapis.com/auth/forms.body` em autorização separada de escrita | Só se prova posterior exigir automação; não necessário para leitura/fechamento manual ou nativo |

Não são necessários API key, service account, delegação em todo domínio, Drive API,
Sheets API, Apps Script API, Pub/Sub ou endpoint de importação público no caminho
recomendado. Informar `formId` explicitamente evita descoberta de arquivos pelo Drive.
Scopes não substituem permissão do usuário ao recurso: provar leitura de todos os
Forms cadastrados e recusa de formulário sem acesso. Não pressupor que só ser
respondente concede acesso às respostas de outros. [Leitura autenticada Forms](https://developers.google.com/workspace/forms/api/guides/retrieve-forms-responses).

O proprietário solicita `access_type=offline` e consentimento quando necessário,
recebe token no backend e mantém refresh token protegido. Revogação e `invalid_grant`
exigem reautorização explícita. Em projeto External/Testing, refresh token com scopes
Forms expira em sete dias; planejar renovação durante a prova. Testing limita até
100 test users, e a exceção dos scopes básicos de identidade não cobre leitura Forms.
[OAuth web server](https://developers.google.com/identity/protocols/oauth2/web-server),
[expiração de tokens](https://developers.google.com/identity/protocols/oauth2),
[audiência Testing](https://support.google.com/cloud/answer/15549945?hl=en).

## Local seguro e configuração futura

Usar `local-data/google-forms-prova/`, coberto por `local-data/` no `.gitignore`.
Guardar JSON dos clientes e futura configuração secreta apenas ali, com acesso
restrito à conta Windows. Tokens de execução devem ser protegidos em repouso por
mecanismo servidor validado antes de persistir; ignorar Git não é criptografia.
Não criar arquivos com valores nesta execução. Não reutilizar ou apagar chaves T02.

Contrato proposto de configuração (nomes ainda não consumidos por nenhum código):
`GoogleLink:ClientId`, `GoogleLink:ClientSecret`, `GoogleLink:RedirectUri`,
`GoogleFormsOwner:ClientId`, `GoogleFormsOwner:ClientSecret`,
`GoogleFormsOwner:RedirectUri`, `GoogleFormsOwner:TokenStorePath` e catálogo local
de `formId/activityId/version/dayDate`. O futuro launcher deverá ler esses arquivos
e passar configuração somente ao backend, sem valores em argumentos/logs.
Não usar `VITE_*`, appsettings versionado, screenshots de consentimento com dados,
localStorage, repositório ou prompts para secrets/tokens. Nenhum comando Google
novo foi criado; comandos atuais são os de [EXECUCAO_LOCAL](EXECUCAO_LOCAL.md).

## Contrato proposto de vínculo e importação

1. POST de início autenticado e com CSRF cria tentativa curta, única, persistida,
   com state, nonce, PKCE S256 e identidade da sessão local. Callback troca código
   no servidor e valida tokens; recusa replay, erro, consentimento parcial e tentativa
   expirada. Não concede login, perfil, acesso comercial ou conclusão de atividade.
2. O cookie T02 é SameSite=Strict. Preservá-lo: callback guarda apenas identidade
   candidata; redireciona para página local fixa. POST de confirmação same-origin,
   com CSRF e a mesma sessão ainda válida, efetiva vínculo em transação. Logout,
   novo login ou troca de usuário cancela a tentativa. Unicidade `(issuer,sub)`;
   colisão de e-mail fica pendente. Retornos não aceitam URL arbitrária.
   A confirmação seleciona uma tentativa opaca vinculada à sessão, mostra a conta
   candidata ao usuário e consome a tentativa atomicamente; nunca usa uma candidata
   global ou a última tentativa de outro fluxo. Callback tem finalidade explícita.
3. Autorização da proprietária exige admin local e confirmação equivalente, purpose
   distinto e scopes efetivamente concedidos. Worker usa token proprietário; aluno
   nunca recebe refresh/access token ou conteúdo de resposta de terceiros.
4. Cadastro de Form começa INATIVO, valida acesso, coleta VERIFIED e snapshot das
   questões/opções/IDs/obrigatoriedade/ramificações e vínculo a atividade/versão.
   Estrutura incompatível ou identidade incerta implica QUARENTENA, sem conclusão.
   Copiar para novo `formId` é o procedimento recomendado para cada nova versão.
5. Carga inicial lista todas as páginas, inclusive respostas sem aluno associado;
   importar com acesso restrito e estado pendente, sem atribuição por texto. Guardar
   `formId` do contexto da requisição, pois list não o inclui em cada resposta.
6. Consultas posteriores usam sobreposição em `timestamp >= ...`, retomada por
   formulário e reconciliação completa periódica. Separar cursor de página do
   watermark temporal: persistir página/cursor atomicamente, mas avançar watermark
   somente ao concluir toda a varredura sem `nextPageToken`, nunca por página ou
   assumindo ordem. Falha na página seguinte repete dados sem perda.
   `nextPageToken` esgotado é condição de término, não tamanho/ordem da página.
   Token inválido reinicia varredura segura, sem apagar importações anteriores.
7. Chave única de resposta `(formId,responseId)`; guardar revisões observadas por
   `lastSubmittedTime` e hash, preservando anterior. Registrar `createTime`,
   `lastSubmittedTime`, chegada e processamento separados. Mesmo timestamp com
   conteúdo diferente sinaliza revisão/anomalia, não sobrescrita silenciosa.
   Updates são atômicos, com exclusão mútua por Form e dedup no banco.
8. Backoff exponencial com jitter para 429/5xx/rede, sem loop infinito. 401 tenta
   refresh controlado; revogação marca REAUTORIZAÇÃO_NECESSÁRIA; 403/404 alerta sobre
   acesso/publicação e preserva histórico. Logs só IDs técnicos opacos, estado e
   contagem; nunca e-mail, respostas, token, código OAuth ou segredo.
9. Versão pertence ao catálogo/snapshot local; `revisionId` Google não é arquivo
   permanente de versões. Mudança no mesmo Form entre consultas pode ser impossível
   de reconstruir. Não afirmar importação histórica de edições nunca observadas ou
   respostas apagadas no Google. Manter edição de resposta desabilitada até P05/P06.
10. Saída da prova é resposta importada/associada ou pendência com motivo verificável.
    Conclusão de domínio depende de elegibilidade e completude do snapshot. Nenhum
    ledger/ponto será implementado nesta preparação; idempotência por atividade em
    T05 continua necessária mesmo com resposta/versão diferentes.

[Listagem, filtro e paginação](https://developers.google.com/workspace/forms/api/reference/rest/v1/forms.responses/list).

## Cotas e operação com muitos formulários

Limites oficiais consultados em 01/11/2026; conferir também quotas efetivas do projeto
antes da prova. Forms API: leituras normais 975/min/projeto e 390/min/usuário/projeto;
`responses.list` é leitura cara, 450/min/projeto e 180/min/usuário/projeto;
escritas 375/min/projeto e 150/min/usuário/projeto. Sem limite diário de requisições
se respeitadas cotas por minuto; tratar 429 com backoff.
Uso padrão consta sem custo adicional; a página anuncia cobrança futura de excedentes
em 2026. Não habilitar billing ou aumento de cota; reconferir política antes da prova.
[Cotas Forms API](https://developers.google.com/workspace/forms/api/limits).

Apps Script: 20 gatilhos/usuário/script; 6 min/execução; tempo diário de gatilhos
90 min conta pessoal ou 6 h Workspace; URL Fetch 20.000/dia pessoal ou 100.000/dia
Workspace. Limites podem mudar e se somam aos dos serviços. Não multiplicar projetos
para contornar cotas. [Cotas Apps Script](https://developers.google.com/apps-script/guides/services/quotas).

Proposta operacional: catálogo com proprietário, atividade, versão, data, snapshot,
última carga completa, checkpoint, erro e próxima tentativa. Um worker com agenda
prioriza Day vigente; arquivados recebem reconciliação menos frequente. Orçamento
por ciclo = soma das páginas de respostas + consultas de estrutura; impor limites
globais e por proprietário. Exemplo de dimensionamento, não benchmark: 365 Forms
com uma página a cada cinco minutos consomem em média 73 listagens/min, mas disparar
todos juntos excederia 180/min da mesma conta. Distribuir chamadas e reservar margem
para backlog/retries. Medir quantidade real de Forms, páginas, donos e latência
antes de prometer escala. Onboarding de cada cópia exige registro e validação;
contagem de resposta no Forms deve reconciliar com importadas + pendentes distintas.

## Day: prova separada de aceitação no Google

Janela proposta conforme regra aprovada: `[00:00 da data, 00:00 da data seguinte)`
em `America/Sao_Paulo`. Converter limites para UTC com fuso, sem confiar no relógio
do navegador. Usar instante de submissão Google para elegibilidade, nunca chegada
da fila. Com edição desligada, primeira/última submissão devem coincidir; se edição
estiver habilitada, política do instante válido depende de P05/P06.

Manter Form sem aceitar respostas antes do dia e configurar fechamento nativo.
Testar link direto antes/depois e formulário carregado antes do fechamento que tenta
enviar depois. Testar fuso do navegador diferente do de Brasília e importação tardia
de envio às 23h59. Abertura via automação exige controle e prova próprios; Forms API
`setPublishSettings` não suporta Forms legados sem `publishSettings` e requer escrita.
[Publicação Forms API](https://developers.google.com/workspace/forms/api/reference/rest/v1/forms/setPublishSettings).

Um ensaio com horário comprimido verifica configuração, mas não substitui a virada
real de Brasília. Se o Google aceitar resposta fora do dia, preservar evidência da
falha e manter C13 BLOQUEADO para aceite; recusar conclusão/pontos na aplicação não
corrige aceitação externa. Não trocar silenciosamente a regra de negócio. Fechamento
nativo documentado é capacidade candidata, não teste já aprovado.

## Plano verificável da prova real

Pré-condições: configuração acima, futura implementação mínima autorizada, banco
test isolado conforme EXECUCAO_LOCAL e dados fictícios. Não limpar dev nem usar
suas contas como fixtures destrutivas. Hoje todos os cenários abaixo estão NÃO
EXECUTADOS; dependências externas/implementação pendentes são bloqueios da prova.

| Caso / critério | Passos futuros e resultado esperado |
|---|---|
| G01 / C10 | Aluno local A, com e-mail local diferente do Gmail, vincula Google A, envia v1 VERIFIED e tem resposta associada somente a A; B fica separado. Token adulterado, audience/nonce errados, state repetido/expirado falham; sessão trocada não efetiva vínculo |
| G02 / C10 | A abre Form com Google B; resposta B não é atribuída a A. E-mail/ID de A digitado não altera isso. Conta não vinculada fica pendente |
| G03 / C09 | Retornar sem enviar, carregar iframe ou forjar mensagem não cria resposta/conclusão |
| G04 / C25 | Proprietária consente leitura; aluno sem acesso proprietário não lê lista; Form sem permissão produz falha tratada. Admin lê importadas, aluno A/anônimo não lê B |
| G05 / C25 | Submeter respostas fictícias de A/B; usar pageSize=1, percorrer todas páginas e comparar IDs/contagem com Google, incluindo pendentes e respostas de múltipla escolha |
| G06 / C11 | Parar leitor, enviar e reiniciar; interromper após persistir uma página e antes do watermark final; repetir página/ciclo e executar dois workers. Cobrir timestamps iguais e ordem não presumida (fixtures identificadas se preciso). Resultado: nenhuma perda nem resposta duplicada |
| G07 / C11 | Submeter nova resposta/versão da mesma atividade; importação preserva fatos distintos. Teste de pontos por atividade fica T05, sem alegar C11 integral |
| G08 / C12 | Capturar snapshot v1, cadastrar cópia v2; preservar v1. Alterar estrutura/coleta no mesmo Form negativo: detectar incompatibilidade, quarentena e ausência de associação automática |
| G08b / C10 | Em cópia negativa, operadora alterna VERIFIED→entrada digitada→VERIFIED entre consultas e registra intervalo conhecido. Mesmo hash final não comprova identidade das respostas do intervalo; manter pendentes e documentar limite de detecção, sem alegar identificação automática do incidente |
| G09 / P05/P06 | Rascunhar, fechar/reabrir na mesma conta e em outra; medir retenção real do rascunho. Em cópia negativa permitir edição e verificar IDs/timestamps; não estender promessa ao 3FM |
| G10 / C13 | Executar antes/às 00:00/23:59/depois, link direto e aba aberta, data Brasília; registrar aceitação Google e timestamps. Início 00:00 incluso permite; fim 00:00 do dia seguinte excluído impede envio. Envio válido processado no dia seguinte mantém elegibilidade; testar também em fuso de navegador diferente |
| G11 / recuperação | Revogar consentimento/retirar acesso em teste; recuperar por reautorização; falhas 429/5xx/paginação podem ser injetadas localmente e devem ser rotuladas SIMULADAS, nunca prova do fornecedor |
| G12 / C15 | Gate inicial e acompanhamento aguardam P03/P04. Planejar acesso à vinculação/ajuda e fronteira 30 dias; não implementar gate presumido |

Registrar por execução: commit, data, ambiente, configuração de coleta, versão,
passos, estado PASSOU/FALHOU/BLOQUEADO/NÃO EXECUTADO e contagens/IDs técnicos
sanitizados. Evidência compartilhada não deve conter corpo de respostas, e-mails
Google, cookies, tokens ou secrets. Capturas locais privadas também ficam fora do
Git. Não chamar todas respostas importadas se faltar página, Form ou pendência.

## Decisões ainda necessárias — P03–P06

| Pendência | Pergunta para Arthur/cliente e efeito |
|---|---|
| P03 | Antes do inicial, quais rotas ficam acessíveis: vínculo Google, conta, ajuda, checkout, renovação e relatos? Admin fica fora do gate? Sem resposta não concluir C15/gate |
| P04 | Acompanhamento abre após 30 dias de calendário em Brasília ou 720 horas do envio inicial? Definir hora/fronteira, sem automatizar por suposição |
| P05 | Quais instrumentos permitem consulta própria, edição e reenvio, especialmente Day? O Google pode oferecer recibos/links de edição? Qual versão de resposta fica vigente? Preservar histórico e impedir exposição de terceiros |
| P06 | Uma conta Google por aluno e uma por vínculo? Como tratar troca/desvinculação, e-mail alterado, conta de terceiros e colisão? Qual prova adicional e responsabilidade de suporte? |
| P06 | Resposta enviada antes do vínculo, durante indisponibilidade ou após troca pode ser associada retroativamente? Com quais limites temporais/auditoria, sem atribuição automática pelo e-mail atual? |
| P06 | Quantos Forms/Days, respostas, proprietários e pico esperado? Qual atraso de importação aceitável e quem reautoriza/recebe alerta? Quem valida cada nova versão e bloqueia edição indevida no Google? |
| P06 / C13 | Abertura controlada somente dentro do dia e fechamento nativo atendem a operação esperada? Se a prova mostrar envio externo fora da janela, qual decisão de negócio será tomada? Até lá C13 não é aceito |

Essas perguntas permanecem abertas; o plano técnico não as resolve. Próxima execução
deve confirmar configuração sem expor valores, obter autorização para implementar a
prova mínima e executar os casos reais antes de alegar integração validada.
