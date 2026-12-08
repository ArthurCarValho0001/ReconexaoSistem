# T04 — triagem para implementação e prova real

**Atualização 04/11/2026:** prova positiva A/deduplicação VALIDADO_INTEGRACAO no
escopo delimitado: uma resposta real/uma revisão, associada exclusivamente a A,
v1 completa; admin 200, anônimo 401, A/B 403; repetição de consulta sem duplicar.
Correção de precisão temporal delimitada testada 19/19 e revisada por segurança.
[Resultado, comandos, limites e cenários restantes](T04_PROVA_POSITIVA.md).
T04 integral não concluída/ACEITA; P03–P06 e Day/link direto continuam pendentes.
Registros seguintes são histórico das etapas anteriores.

Data: 02/11/2026. Estado atual: IMPLEMENTADO e VALIDADO_LOCAL no escopo local;
prova Google real aguardando ação humana, sem VALIDADO_INTEGRACAO ou ACEITO.
Branch `task/t04-forms-prova`; HEAD `56d4d92d6cebe2e53a42734e2f24f3acd3972e50`.
Autor: Codex principal. Preservadas cinco modificações documentais e dois documentos
novos da preparação, presentes antes desta execução. Código/migrações adicionados
na retomada autorizada abaixo; triagem inicial mantida como histórico.

## Resultado atual e próximo passo humano

### Prioridade à prova positiva — 04/11/2026

Arthur retificou a conta esperada A para o endereço com dois `o` e pediu preservar
o vínculo se correspondente, sem refazer configurações/testes. Leitura confirmou
vínculo atual correto criado por ação humana às 13:40:49 Brasília, mantido intacto.
Saúde API/UI, owner, Form e baseline real vazio conferidos. A continuação está em
[T04_PROVA_POSITIVA](T04_PROVA_POSITIVA.md), aguardando uma resposta humana; nenhuma
nova manutenção, autorização ou submissão executada pelo agente nesta etapa.

### Correção A executada em dev — 04/11/2026

Após autorização específica de Arthur, implementados GoogleDevLinkRepair.cs,
branch CLI --repair-google-proof-link em Program.cs, testes dedicados e launcher
scripts/google-dev-link-repair.mjs integrado a local.mjs. Sem endpoint HTTP,
sem migrations novas ou alteração de política P06.

Backend único editor de backend/testes; principal fez scripts após handoff.
Segurança/QA revisaram somente leitura. Ajuste de privacidade incorporado: dados
específicos da prova em configuração ignorada; fingerprint da identidade impede
atuar sobre vínculo diferente. Argumentos/logs/respostas sem chave/backup/conteúdo.
Configuração raiz/passagem de subject ao filho somente em memória/ambiente.

| Verificação/ação | Resultado real |
|---|---|
| Build backend | PASSOU, zero avisos/erros, execução escalada após csc/MSB5021 cancelado no sandbox |
| Foco GoogleDevLinkRepairTests | 21/21 PASSOU em test isolado; inclui backup não recuperável antes de remover |
| Regressão .NET anterior ao último teste adicional | 92/92 PASSOU; sem alegar execução única de 93 casos |
| Falha inicial dos testes | Guard de limpeza temporária com separador duplicado corrigido; foco 20/20, depois 21/21 após cenário extra |
| Revisão segurança/QA | Guards de ambiente/conta/identidade/baseline/backup/locks/preservação favoráveis; scripts revalidados após retirar dado pessoal literal |
| node --check scripts e git diff --check | PASSOU |
| Serviços antes da execução | API/worker sem processo e sem listener 5001; launcher checa IPv4/IPv6 |
| node scripts/local.mjs repair-google-proof-link | PASSOU, exit 0, status repaired, removedLinks=1, invalidatedAttempts=0 |
| Baseline Forms API dentro da operação | Consulta real atual sem filtro/zero respostas, LastSyncAt 04/11 13:28:25 Brasília, LastError null |
| Backup antes da remoção | Arquivo exclusivo cifrado, ACL do usuário, flush; leitura/decriptação e comparação em memória com vault original e novo provider DPAPI persistido |
| Backup/chaves fora do Git | Conferência booleana: um backup dev, todos backups/chaves ignorados e keyring Google protegido DPAPI, sem mostrar conteúdo/caminho |
| Estado A após execução | Zero vínculos, sessão revogada, zero tentativas pendentes; históricos preservados |
| Tentativas invalidadas | Zero: não havia awaiting_google/candidate; usadas/expiradas não se tornam reutilizáveis e ficam no histórico |
| Preservação | Hashes estáveis para contas/senhas/perfis, outros usuários/vínculos, owner identidade/autorização, estrutura/cadastro Form, relatos e auditoria prévia; três contas, mesmo container/volume/config de senha |
| Respostas/revisões | Zero antes/depois; nenhuma resposta apagada ou reassociada |
| Auditoria de manutenção | Um evento google_link_cleared_dev_proof; prefixo anterior preservado |
| Reinício e HTTPS | API Google dev e Vite ativos, ready/UI 200 com certificado validado |

O consentimento/grant proprietário permanece authorized. Refresh normal durante
baseline pode renovar conteúdo cifrado do token; não foi revogado/substituído
consentimento nem alterada identidade/autorização proprietária. Não foi editado
e-mail/sub do vínculo removido e nenhum vínculo novo foi criado pela manutenção.
Utilitário sem sobrescrita de backup e sem restauração automática da identidade
divergente. Arquivos privados de preservação contêm apenas hashes/metadados fora
do Git; artefato de backup contém identidade antiga somente cifrada.

Pendência: ação humana no navegador para novo OAuth de A, conferir candidata e
confirmar. Sem respostas enviadas, sem commit/push/merge/publicação ou produção.
T04 não concluída nem aceita. Evidência da nova identidade correta será coletada
após a confirmação de Arthur; o agente não a confirmará por ele.

### Correção A aprovada — execução em preparação em 04/11/2026

Arthur autorizou explicitamente preparar/testar/executar somente Development/dev
para aluno local A, com backup cifrado recuperável e baseline atual antes da
remoção, preservando demais dados e aguardando nova autorização humana Google.
Backend recebeu ownership de novo utilitário/testes e branch CLI em Program;
segurança acompanha sem editar nem acessar segredos/dev.

Serviços estavam desligados. Sandbox negou rede/execução Docker; escalada mostrou
API/UI não escutando e Engine ausente. Docker Desktop existente iniciado oculto,
sem instalar/desativar proteções, seguido de docker-info bem-sucedido, test-db-up
e db-start saudáveis, sem recriar volume dev. Snapshot local ignorado de hashes/
contagens para posterior preservação: três usuários, zero importações/revisões,
um vínculo errado A e owner authorized. Hashes privados/conteúdo não exibidos.
Ainda não é baseline Google atual; este será verificado pelo utilitário aprovado
com a API/worker parados antes de permitir remoção. Nenhuma remoção nesta etapa.

### Retomada e revisão do procedimento — 04/11/2026

Arthur pediu continuar após esgotamento do limite. Git conferido: mesma branch
task/t04-forms-prova, HEAD56d4d92d6cebe2e53a42734e2f24f3acd3972e50 e mudanças
locais preservadas. Retomada limitada à preparação do procedimento já solicitada;
não interpretada como aprovação para remover vínculo antes de apresentar o plano.

Segurança `/root/t04_revisao_seguranca_impl` reativada para leitura do plano/código,
sem editar ou acessar segredos/banco. Retorno: sem bloqueador conceitual, com
ajustes incorporados de modos Test/Development e destinos exatos, backup testado
por decriptação/comparação em memória, pausa efetiva do worker, ordem de locks e
exatamente uma remoção, guards transacionais e baseline externo atual.

[Plano revisado](../T04_CORRECAO_VINCULO_DEV.md) apresentado para aprovação específica.
Nenhuma alteração dev, chamada Google, novo OAuth, utilitário ou teste executado
nesta retomada; somente leitura e documentação. Baseline/estado de 02/11 mantidos
como histórico e sujeitos a reconferência antes da execução. P06/T04 não concluídas.

### Pedido de correção do vínculo A — plano não executado

Em 02/11/2026, Arthur confirmou que A deve usar o endereço originalmente informado,
sem o caractere adicional, e pediu apresentar procedimento antes de alterar.
Reconferência read-only às 15:55:01 Brasília: um vínculo divergente conhecido,
zero respostas importadas/associadas, owner authorized e Form active/sem erro.
[Plano pontual dev](../T04_CORRECAO_VINCULO_DEV.md) preparado para revisão: baseline,
pausa API/worker, arquivo protegido do vínculo antigo, transação restrita/locks,
invalidação de tentativas/sessão A e nova prova OIDC da conta correta. Utilitário
de manutenção não implementado; nenhuma remoção/troca executada ou autorizada ainda.
Não editar apenas o e-mail: sub pertence à conta efetivamente autenticada anterior.

### Investigação de grafia A — 02/11/2026

Arthur pediu rastrear divergência entre e-mail relatado na tela e persistência,
sem alterar vínculo. Diagnóstico realizado:

1. SQL filtrado pelo usuário local A no banco reconexao_dev. Comparação por bytes
   UTF-8 (e em minúsculas) com o endereço informado falhou; persistido tem 30
   caracteres/bytes e informado 29. Comparação em memória localizou somente um
   `o` adicional ao final da parte local, antes do domínio. Não é caixa/Unicode/
   espaço externo nem e-mail das outras contas de teste. Endereços completos não
   reproduzidos nesta evidência; diferença explicitada ao usuário no chat.
2. Conferidos apenas campos não secretos da configuração API: 127.0.0.1:55432,
   reconexao_dev, reconexao_dev_app. Sem troca de ambiente observada.
3. Login normal da fixture A, previamente avisado por substituir a sessão anterior
   (regra de sessão única), e GET /api/auth/session: papel aluno, userId idêntico
   ao selecionado pelo SQL. Não foi criada sessão por bypass ou escrita SQL.
4. GET /api/google/link direto e pelo proxy Vite /api/google/link: ambos 200,
   linked true, e-mail exatamente igual ao SQL e entre si, mesmo linkedAt,
   Cache-Control no-store, HTTPS validado. Comparação com endereço informado segue
   falsa. Nenhum cookie/password/sub/token impresso. Logout diagnóstico 204.
5. Módulo GooglePanel.tsx servido pelo Vite retornou 200 e foi conferido: setEmail
   recebe state.email desse GET, sem endereço hardcoded. Consulta backend é
   AsNoTracking por NameIdentifier da sessão, não por parâmetro/e-mail do navegador.
6. OIDC aceita e-mail somente após assinatura RS256/JWKS, issuer, audience/azp,
   expiração/iat, nonce e email_verified. Única transformação do endereço é
   ToLowerInvariant; confirmação persiste a candidata. Não foi reaberto/revalidado
   ID Token descartado; houve revisão do caminho que validou a conta real.
7. CUA novamente sem native pipe/browser host; DOM/texto da aba do usuário não
   inspecionado diretamente. Não afirmar que se leu sua tela. API, proxy, módulo
   servido e banco foram comparados; relato manual diverge desses dados atuais.

Conclusão delimitada: consistência entre usuário autenticado, banco, API e proxy;
diferença objetiva de grafia entre endereço informado e conta efetivamente vinculada.
Não encontrada corrupção/transformação que introduza caractere na implementação
verificada. OIDC comprova posse da conta efetiva, não a intenção de seleção de A.
Solicitado decidir se o endereço esperado estava incompleto ou se é necessário
planejar correção específica do vínculo. Não remover/normalizar/trocar vínculo,
reiniciar OAuth ou liberar envio por suposição. Registro e linkedAt preservados.

`/root/t04_revisao_seguranca_impl` revalidou o caminho por leitura, sem segredos,
testes ou edições; confirmou limites e necessidade de decisão. Nenhuma alteração
de código/teste/migração, Google ou vínculo. Somente documentação, com validação
read-only e autenticação local normal. Sem repetir suíte sem mudança de código.

### Vínculo A registrado, endereço esperado divergente — 02/11/2026

Arthur informou concluir vínculo A sem enviar respostas. Inspeção sanitizada por
comparações booleanas e eventos confirmou:

- Exatamente um GoogleIdentityLink ligado ao usuário local A, perfil aluno;
  issuer normalizado Google correto e subject presente, sem exibir esse identificador.
- Eventos `oauth_started` às 15:31:11, `oauth_candidate` às 15:32:35 e
  `google_linked` às 15:32:45 Brasília. Tentativa link `used`, conteúdo temporário
  protegido limpo. Fluxo real chegou à validação e confirmação, sem reabrir tokens.
- O caminho real Exchange/ValidateToken exige assinatura RS256/JWKS, issuer,
  audience/azp, expiração/iat, nonce e email_verified=true antes da candidata;
  confirmação exige sessão original, CSRF e consumo atômico. A auditoria comprova
  conclusão desse fluxo; não se afirma revalidação posterior de token já descartado.
- E-mail do vínculo NÃO coincide com o informado como conta de teste A. Comparação
  sem diferenciar caixa também falhou; não há espaços externos. Domínio Gmail,
  sem coincidir com as outras duas contas de teste previstas. Valor efetivo não
  reproduzido em docs/logs; perguntado ao usuário qual endereço a UI exibe e se é
  a conta pretendida para A. Não inferir equivalência/alias nem trocar vínculo.
- Form continua active/LastError null, última consulta observada às 15:30:45
  Brasília. Zero respostas importadas/pendentes no momento da leitura; conta
  local B existe, mas ainda não orientada a enviar respostas.

Classificação: vínculo técnico real concluído; cenário positivo de associação com
a conta esperada A AINDA PENDENTE de conferência humana. Pausada etapa de envio,
sem alterar/limpar vínculo ou decidir política P06. Nenhum código/teste/migração,
Forms ou credencial alterados nesta inspeção; somente documentação atualizada.

### Baseline real do Form confirmado — 02/11/2026

Arthur cadastrou `t04-forms-prova`, versão 1, e informou não ter enviado respostas.
Inspeção somente de metadados no dev em 15:05:21 Brasília (18:05:21 UTC):

| Item | Evidência real |
|---|---|
| Proprietária | `authorized`; efetivada às 14:58:09 Brasília |
| Catálogo | Registro `8ea3e069-814f-4381-afcd-8bb785526e63`, activityId `t04-forms-prova`, versão 1, kind proof, status active; Form ID confere com o recebido |
| Configuração lida pela API | Snapshot com coleta VERIFIED e cinco itens, todos perguntas obrigatórias; sem expor títulos/conteúdo |
| Varredura completa | LastCompleteScanAt 15:01:37 Brasília, evento `form_sync_completed` persistido |
| Última consulta bem-sucedida | LastSyncAt 15:02:01 Brasília, segundo `form_sync_completed`, LastError null, Watermark null |
| Respostas no Google no instante dessa consulta | Zero: importer executou listagem sem filtro temporal (Watermark null), percorreu até ausência de nextPageToken e confirmou transação; qualquer resposta seria persistida, inclusive pendente |
| Banco para esse registro | Zero GoogleImportedResponse, zero pendentes, zero revisões |
| Falhas/reconciliação | Zero eventos form_sync_failed/form_quarantined no dev; NextSyncAt 15:07:01 Brasília é agendamento normal, não falha ou pendência de resposta |

Confirmação de zero externo fundamentada na varredura real autenticada concluída,
no código do importador e na auditoria/estado transacional, NÃO apenas em tela vazia.
Não foi feita requisição extra direta usando tokens fora do backend. A afirmação
refere-se ao instante da última consulta Google (15:02:01), não a garantia permanente
contra envios posteriores. Console da API não apresentou saída nova na leitura;
auditoria persistente é a evidência de sucesso, não ausência de mensagens de console.
Não há logs de corpos privados/segredos para exibir.

Classificação: PROVA REAL parcial da autorização proprietária, leitura de estrutura
e baseline vazio; não comprova ainda associação A/B, importação não vazia,
deduplicação de respostas reais, retomada, versões ou Day. T04 não concluída.
Próximo passo: vincular Google de A/B às respectivas contas locais ANTES dos envios,
com confirmação humana a cada autorização. Nenhuma resposta enviada pelo agente.
Somente documentação alterada nesta conferência; sem testes locais repetidos,
commit/push/merge/publicação ou alteração do formulário.

### Proprietária confirmada e chave da prova — 02/11/2026

Arthur informou estado Autorizada e pediu esclarecer o campo de atividade antes
de cadastrar. Leitura de estados/catálogo confirmou `authorized`, nenhum registro
em GoogleFormRegistration e zero GoogleImportedResponse. Zero importadas NÃO
comprova contagem de respostas no Google; baseline API segue pendente.

Código/modelo conferidos: ActivityId é texto no próprio registro de integração,
sem FK/entidade de atividade prévia; unicidade de FormId e ActivityId/Version no
banco; respostas por RegistrationId/ResponseId e autoria via vínculo Google.
Registrada a chave técnica **t04-forms-prova**, versão 1, tipo proof, para primeiro
cadastro pela UI de Arthur. Nenhum cadastro/alteração de banco ou chamada Forms
autenticada foi feito pelo agente nesta orientação. Não é atividade pedagógica
T06, regra de negócio nova ou pontuação. Documentação somente, sem teste funcional
novo necessário. Helper de leitura inicial falhou por aspas JS antes de executar;
consulta simplificada corrigida retornou os estados acima, sem segredos.

### Correção da confirmação expirada — 02/11/2026

Arthur relatou mensagem genérica de conflito ao confirmar. Consulta somente de
status/expiração/presença de conteúdo protegido confirmou todas as tentativas
expiradas e nenhuma proprietária efetivada; não foi lida identidade ou token.
Backend corretamente retornava 409 `attempt_unavailable` após dez minutos desde
início da autorização. A UI não distinguia isso de conflito de política P06.

Correção somente frontend: `GooglePanel.tsx` interpreta o código conhecido,
remove candidata vencida, explica reinício, exibe prazo em Brasília e expira o
botão em memória ao chegar ao prazo. Conflitos reais de proprietária/vínculo têm
mensagens próprias. Não houve aumento de TTL, confirmação automática ou alteração
de backend/banco/contas/Forms. `google.spec.ts` acrescentou dois testes explicitamente
SIMULADOS de resposta 409 e timer, sem Google real.

- Build frontend PASSOU (TSC/Vite, execução escalada por restrição conhecida).
- QA `/root/t04_qa_execucao`: foco Google 4/4 PASSOU em 4,4 s, revisão por leitura sem
  novo bloqueador. Dois cenários anteriores com backendtest/Google disabled;
  dois novos simulação de UI. Nenhum teste considerado prova Google.
- API dev pausada, API test isolada usada no foco, depois encerrada e dev
  `api-google` restaurada. Sem testes destrutivos ou semeadura em dev nesta correção.
- `git diff --check` PASSOU. Sem commit/push/merge/publicação.
- Próximo passo: nova autorização proprietária e confirmação imediata após retorno,
  dentro do prazo exibido, aguardando confirmação humana antes do baseline real.

Atualização posterior em 02/11/2026: Arthur informou ter autorizado a proprietária.
Consulta de estados/contagens via Docker/psql (sem tokens/payloads) encontrou duas
tentativas owner `candidate`, zero autorização efetivada e zero Forms cadastrados.
Callback OAuth real chegou, mas confirmação local ainda pendente; solicitado
confirmar a candidata pela UI antes de prosseguir. Não foi usado token de candidata
para contornar a confirmação. Nenhuma leitura Forms/envio realizado nesta retomada.

Arthur também reiterou o protótipo como referência visual. URL e fonte versionada
registradas em [REFERENCIA_VISUAL](../REFERENCIA_VISUAL.md), sem alegar inspeção
renderizada. Leitor web retornou inacessibilidade; CUA retornou indisponibilidade
do native pipe/browser access host; conector GitHub permitiu consulta pública de
HTML/CSS/trechos JS e SHA. Sem alterar layout ou regras do protótipo nesta etapa.

Implementados OAuth aluno/proprietária separados, correlação/state/nonce/PKCE,
validação JWT/JWKS, callback candidata e confirmação com sessão/CSRF, vault DPAPI,
modelos/migrações, importador paginado, revisões/deduplicação/quarentena, worker,
API administrativa, interface mínima e launcher opt-in. Sem T05/pontos/3FM/gates.
Arquitetura/endpoints/configuração em [T04_FORMS_EXECUCAO](../T04_FORMS_EXECUCAO.md)
e [CONTRATOS_API](../CONTRATOS_API.md).

Arthur confirmou manualmente cinco perguntas obrigatórias, coleta Verificados,
edição/resumo desabilitados, limite de uma resposta desabilitado, acesso A/B e
nenhuma resposta anterior; nenhuma enviada durante conferência. Isso é evidência
humana. Ainda não houve OAuth, leitura Forms ou submissão real. Projeto/audiência/
usuários/API habilitada não foram consultados remotamente pelo agente.

Aplicação Development em https://localhost:5173, API https://localhost:5001,
dev persistente com `api-google` e Vite em execução. Admin/proprietária ainda
`not_authorized`; aluno A `unlinked`. Aguardar Arthur entrar com admin local,
clicar Autorizar conta proprietária, selecionar sua conta proprietária Google de
teste e conferir a candidata retornada antes de Confirmar conta Google. Não
cadastrar/enviar respostas nesta primeira interação; depois comprovar baseline.
Não pedir novos secrets ou senha Google. Credenciais A/admin somente na resposta
final conforme exceção AGENTS; nenhum valor nesta evidência.

| Validação da implementação | Classe / resultado real | Limites |
|---|---|---|
| `dotnet build Reconexao.slnx --no-restore` | PASSOU, zero avisos/erros | Build local; repetido após correção do registro DI |
| `node scripts/local.mjs test --filter FullyQualifiedName~Google` pelo backend | TESTE AUTOMATIZADO 20/20 | PostgreSQL test real, adapter/HTTP fictícios controlados, RSA/JWKS de teste; sem Google real |
| `node scripts/local.mjs test` pelo backend e novamente principal após ajuste DI | TESTE AUTOMATIZADO 72/72 em cada execução, zero falhas/ignorados | Total inclui os 20 Google; não somar como 92 testes |
| `npm.cmd --prefix src/frontend run build` | PASSOU | TSC/Vite; sandbox esbuild bloqueou acesso inicialmente, repetido escalado; sem instalar pacotes |
| QA `npm.cmd --prefix src/frontend run test:e2e -- auth.spec.ts reports.spec.ts foundation.spec.ts` | TESTE AUTOMATIZADO 15/15 Chrome | API/test reais e fixtures locais; rede simulada nos casos já identificados |
| QA `npm.cmd --prefix src/frontend run test:e2e -- google.spec.ts` | TESTE AUTOMATIZADO 2/2 após correção | Google desabilitado; retorno forjado/checkboxes/perfis/logout, não OAuth real |
| QA Chrome context `ignoreHTTPSErrors:false`, UI e API health | PASSOU 200/200 | Confiança TLS browser, sem login Google |
| Node HTTPS com CA PEM explícita, UI e API ready | PASSOU TLS verificado e 200/200 | Sem bypass de certificado |
| `node scripts/google-local.mjs` | PASSOU | Estrutura/callbacks/projeto/ignore/distinção dos dois JSONs; não comprova grants/revogação Google |
| `node scripts/local.mjs migrate` após corrigir DI | PASSOU | Dev 3→5 migrações, mesmo container/volume; relatos preservados |
| `node scripts/local.mjs auth-seed` explícito | PASSOU | A/admin preservados, só B fictício acrescentado: 2→3 usuários, hash do auth-dev.json inalterado; sem direitos comerciais |
| Smoke HTTPS dev A/admin com cookies em memória | PASSOU login200/start200/logout204, scopes mínimos/PKCE/correlação Secure HttpOnly Lax | Nenhuma URL/token/senha impresso, nenhuma navegação Google; duas tentativas locais não utilizadas expiram normalmente |
| Keyring Google: checks booleanos XML | PASSOU, uma chave com encryptedSecret/DPAPI | Nenhum conteúdo de chave mostrado; diretório separado T02 |
| Smoke Chrome dev A/admin a 390px, sem ignorar TLS | PASSOU login/botão Google habilitado/logout | Sem Google; capturas locais ignoradas; admin conferido visualmente sem overflow |
| `git diff --check` final | PASSOU | Sem commit, push, merge ou publicação |
| OAuth/Forms/baseline/A-B real | NÃO EXECUTADO / AGUARDANDO INTERAÇÃO | Próximo passo é proprietária autorizar no navegador; nenhuma resposta enviada |
| C13/C15 integral | BLOQUEADO para aceite | Prova Day externa/P03/P04 ainda pendentes; C11 pontos pertence T05 |

## Arquivos e revisão da implementação

Novos backend: `GoogleModels.cs`, `GoogleTransport.cs`, `GoogleIntegration.cs`,
`GoogleFormsImporter.cs`; alterados `Program.cs`, `FoundationDbContext.cs` e snapshot.
Migrações `20261102162303_GoogleFormsIntegration` e
`20261102162610_GoogleOAuthCorrelation` com Designers. Testes novos
`GoogleIntegrationTests.cs`, `GoogleTransportTests.cs`. Frontend: `GooglePanel.tsx`,
`AuthPanel.tsx`, `style.css`, `google.spec.ts` e matcher Playwright. Launcher
`scripts/google-local.mjs` e `scripts/local.mjs`. Documentação: estado, plano,
integrações, contratos, arquitetura, execução, pendências, plano histórico e evidências.

Delegações aguardadas, máximo de dois subagentes simultâneos:

- `/root/t04_backend_implementacao` backend: único editor backend/testes, contrato
  explícito; compilação/migrações/tests realizados, depois fonte congelada para
  principal editar frontend/scripts. Full regressão rodou sem escrita simultânea.
- `/root/t04_pesquisa_execucao` pesquisador: somente leitura/fontes oficiais; retornou
  limites/scopes/revogação por projeto, flags não expostas e formulário público
  inacessível pela ferramenta. Não interpretou essa falha como inexistência do Form.
- `/root/t04_revisao_seguranca_impl` segurança: somente leitura, acompanhou e
  revalidou correlação OAuth, sessão concorrente, reautorização, refresh/locks,
  default desabilitado e DI explícita. Não executou integração nem leu secrets.
- `/root/t04_qa_execucao` QA: somente leitura e execução dos testes existentes;
  17/17 E2E e TLS Chrome. Não alterou fonte/docs. Retornou limites da prova local.

Achados resolvidos: alto relay de URL OAuth (cookie correlação independente);
médios corrida de sessão e owner tokens obsoletos/reautorização (locks/revalidação/
identidade separada); default Google herdável (false explícito no launcher).
Correções confirmadas por segurança e testes locais. Não afirmam ausência universal
de risco nem comportamento real SameSite no retorno do Google.

Falhas adicionais reais e correções:

- Build frontend esbuild e startup API sem escalada falharam por acesso sandbox
  (certificado/armazenamento/EventLog); execução escalada passou, sem desligar TLS,
  reinstalar programas, confiar/limpar/regenerar certificados ou mexer em proteções.
- Primeira migração dev falhou antes de migrar por ambiguidade dos dois construtores
  GoogleVault, exposta pela validação DI de Development. Registro por factory explícita
  corrigiu; migração e startup dev passaram, full72/72 repetido após essa mudança.
- Um E2E novo esperava 401 imediatamente após clicar logout, ainda em andamento;
  recebeu503 com sessão anterior. Teste passou após aguardar tela Entrar, como os
  testes existentes; QA revalidou2/2, sem alteração da segurança do logout.
- Dois helpers de smoke dev falharam no seletor com acento no pipeline PowerShell;
  diagnóstico mostrou UI/botão presentes. Repetição com seletor ASCII/regex passou
  para A/admin. Nenhuma resposta/segredo Google usado nessas inspeções.
- Patch documental agrupado falhou por título divergente de EXECUCAO_LOCAL;
  nenhuma edição parcial ocorreu; reaplicado com contexto correto.

Limites operacionais: transação integral por varredura, máximo mil páginas por
passagem, sem cursor durável; estruturas simples suportadas, sem uploads/grades/
ramificações; Gmail somente nesta política; confiança na operação VERIFIED entre
consultas; Google não fornece sub nem histórico completo de edição; DPAPI usuário
Windows e computador local ligado. Produção exige identidade/retentiva/P11, key
management/backup/recuperação, OAuth verification/audiência e capacidade/P06
definidos. Nenhum fornecedor contratado ou billing habilitado.

As seções seguintes preservam a triagem inicial e as decisões durante a implementação.

## Retomada autorizada após confirmação

Ainda em 02/11/2026, Arthur confirmou que os dois clientes foram recriados e os
anteriores invalidados, com os novos JSONs locais. Confirmação humana recebida;
não é alegação de revogação comprovada por requisição técnica. O bloqueio de uso
foi liberado e a implementação local foi novamente autorizada. O usuário forneceu
ID/link do Form de prova, mas expressamente NÃO confirmou suas configurações.
Nenhuma resposta havia sido enviada segundo sua informação. Os parágrafos da
triagem abaixo são histórico, não condição ainda pendente de invalidação.

- Nova inspeção sanitizada confirmou dois clientes Web distintos, projeto esperado,
  callbacks específicos exatos, campos presentes e ignore, sem imprimir valores.
- API/UI estavam desligadas: tentativas HTTPS com CA explícita às portas 5001/5173
  deram ECONNREFUSED; não houve bypass de TLS.
- Primeira preparação de test falhou por acesso negado ao executável Docker Desktop
  no sandbox; `node scripts/local.mjs test-db-up` com execução escalada foi aprovado
  e iniciou somente `reconexao-test-db-1`, saudável, sem mudar dados dev.
- Leitura inicial tentou `src/frontend/src/App.tsx`, inexistente; corrigida para
  `main.tsx` e `AuthPanel.tsx`. Helper inicial CommonJS usou await no topo e falhou
  antes de executar; envolvido em função async e repetido com resultados acima.
- Especialistas backend (editor backend/testes) e pesquisador (somente análise)
  acionados em par; pesquisador retornou fontes atuais. Segurança acionada após
  seu término para revisar desenho/código, sem edição ou acesso a segredos.
- Pesquisa confirmou que edição/resumo/limite de uma resposta não são expostos
  por FormSettings; pedido de conferência humana enviado, ainda pendente.

Estado atual desta retomada: IMPLEMENTAÇÃO EM ANDAMENTO, sem prova real, testes
funcionais ou aceite ainda. Esta seção será complementada pelos resultados reais.

Decisões técnicas surgidas da revisão durante implementação (ainda sujeitas aos testes):

- Callback exige correlação de navegador por cookie próprio Secure/HttpOnly/Lax,
  com segredo aleatório distinto do state. Sessão principal continua Strict;
  confirmação exige sessão original/CSRF e consumo atômico da tentativa. Evita
  relay da URL de autorização entre navegadores, que state/nonce/PKCE isolados
  não impediam no desenho inicial.
- Confirmação revalida sessão/role/stamp sob bloqueio da linha do usuário, para
  serializar com login/logout/reset. Autorizações/refresh/revogação compartilham
  trava e releitura de estado, evitando restaurar token já revogado.
- A implementação inicial opta por transação de varredura completa, com watermark
  somente no final. Páginas são escritas na transação, mas falha reverte toda a
  passagem; retomada reinicia a consulta com sobreposição, sem cursor incremental
  durável. Isso diverge da otimização de persistência incremental do plano e
  aumenta custo/tempo de transação em backlog; não prometer escala sem medições.
- Vault Google separado usa Data Protection com chaves protegidas por DPAPI do
  usuário Windows, sem alterar as chaves T02. Produção/outros sistemas exigem
  desenho operacional próprio e não estão homologados por esta entrega local.

## Escopo e condição de parada

Arthur autorizou implementar T04 e executar prova delimitada, mantendo T05/pontos,
3FM e pagamentos fora do escopo. O pedido também exige confirmação humana de que
o cliente OAuth do aluno anteriormente exposto foi recriado ou o segredo substituído
e invalidado, antes de usar credenciais; manda interromper por risco não resolvido.
Essa confirmação foi solicitada e não estava disponível nesta triagem. Nenhuma
requisição OAuth ou Forms autenticada foi feita. Validação estrutural local não prova
invalidação de segredo nem autorização efetivamente concedida no Google.

## Histórico dos comandos da triagem inicial

| Verificação | Resultado / limite |
|---|---|
| `git status --short --branch`, `git rev-parse HEAD`, `git diff --stat` | PASSOU: branch esperada e base da preparação; alterações documentais preexistentes preservadas |
| Leituras do pedido anexado, AGENTS, plano T04 integral, decisões/estado/integrações/contratos/pendências/plano, fluxo/execução/requisitos/regras/escopo/critérios | Realizadas; saídas agrupadas extensas foram truncadas, plano relido em trecho delimitado; sem presumir implantação de funcionalidade documentada |
| Busca `rg` em backend/frontend/scripts e leitura Program/Auth/vite config | Não há integração Google implementada. Cookie e antiforgery Secure/Strict; proxy Vite valida API com CA PEM explícita |
| `git check-ignore` nos caminhos informados | Ignorados por regra; isso não prova existência. Inspeção posterior confirmou ENOENT para `oauth-aluno.json` e `oauth-proprietaria.json` |
| Leitor Node local: parse JSON e checks booleanos, sem imprimir valores | Dois JSONs com nomes originais de download encontrados: ambos Web, projeto esperado, client ID/secret presentes, callback específico exato em cada arquivo |
| `git check-ignore --quiet` para cada arquivo realmente encontrado, executado pelo leitor | PASSOU: ambos ignorados; nomes originais/client IDs não reproduzidos nesta evidência |
| `dotnet dev-certs https --check` | FALHOU: `No valid certificate found.`; nenhuma criação/exportação/trust/clean executada |
| Node `crypto.X509Certificate` sobre PEM local e correspondência com chave | PASSOU: parse, validade temporal, hostname localhost e chave correspondente; expira em 28/10/2027. Não prova certificado selecionado pelo Kestrel nem confiança Windows/browser |
| Testes automatizados/build/migrações | NÃO EXECUTADOS nesta triagem; nenhum banco iniciado/alterado |
| Autorização/vínculo/envio/importação/reconciliação reais | NÃO EXECUTADOS; confirmação de segurança e dados do Form pendentes |

## Dados e verificações pendentes

Triagem por `/root/t04_triagem_seguranca` (tipo seguranca), somente leitura, aguardada:
classificou credencial exposta sem confirmação de invalidação como achado alto;
validade estrutural não comprova revogação. Confirmou que cookie Strict e proxy
`secure:true` devem ser preservados. Não acessou segredos nem realizou testes/OAuth.
Demais papéis ficam para retomada após a condição de parada, sem iniciar edição.

- Confirmação explícita de invalidação da credencial exposta e de que o JSON local
  corresponde à credencial vigente. Não solicitar valores ou senha Google.
- ID de edição e link de resposta do formulário. Confirmar cinco perguntas
  obrigatórias, coleta Verificados, edição/resumo desabilitados, limite de uma
  resposta desabilitado apenas para prova, acesso A/B e ausência de respostas prévias.
- API habilitada, audiência External/Testing e usuários/scopes configurados são
  informações de Arthur, ainda não verificadas remotamente. O JSON não comprova isso.
- Resolver caminho dos dois JSONs sem trocar/altera-los antes da confirmação.
- Validar TLS em execução e confiança do navegador, investigando diferença entre
  consulta do armazenamento dotnet e PEM válido sem enfraquecer verificação HTTPS.
- P03–P06 continuam abertas; sem criar gate, política retroativa ou regra de edição.

## Retomada

Após confirmação humana de segurança, retomar a implementação já autorizada com
backend como editor de arquivos explicitamente atribuídos; pesquisador valida fontes
atuais, segurança/QA revisam e revalidam em pares com máximo de dois subagentes.
Novos endpoints, persistência, proteção de tokens, launcher local, UI e testes ainda
precisam ser implementados. O plano de referência é [T04_FORMS_PROVA](../T04_FORMS_PROVA.md).
Não solicitar autorização geral novamente; aguardar interações Google no navegador
nos pontos necessários e autorização específica antes de alterar/enviar Form.

Nenhuma credencial/token/resposta foi registrado nesta documentação. Sem commit,
push, merge, publicação, alteração Google ou exclusão de arquivos/branches.
