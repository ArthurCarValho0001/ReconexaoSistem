# Estado do projeto para retomada

D33 — ordem posterior de Arthur: retirar integralmente a operação Google Forms e OAuth dedicado. Plataforma exclusivamente nativa; tabelas/migrações/evidências anteriores são arquivo histórico, não integração ativa. Esta decisão substitui orientações de coexistência/pausa/sync abaixo. Remoção IMPLEMENTADA/VALIDADO_LOCAL em14/12: backend175/175, regressão navegador44/44, nativos reais6/6, controles30/54/10; builds e schema/histórico preservados. [Evidência D33](evidencias/RETIRADA_FORMS_D33.md).

13/12/2026 — D32 IMPLEMENTADO / VALIDADO_LOCAL: gerenciador nativo, editor, preenchimento, categorias,3FM e coexistência Google. Build limpo;277/277 .NET,47/47 regressão Playwright anterior,54/54 catálogo controlado,30/30 nativos controlados e6/6 nativos reais. Migrations limpa/upgrade18 e Dev persistente preservado com backup. Publicado no [PR#13](https://github.com/ArthurCarValho0001/ReconexaoSistem/pull/13), draft para revisão. Sem aceite ou produção; instrumento/matriz/vetores oficiais e integração PR#12 pendentes. [Evidência final](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md).

Em 13/12 o .NET local foi atualizado para o SDK 10.0.405 com runtimes 10.0.16, que corrigem o CVE-2026-136581 da homologação. O `global.json` agora exige o SDK 10.0.405. [Evidência da atualização](evidencias/ATUALIZACAO_DOTNET_2026_12_13.md)

Em 13/12 a autorização Google da proprietária foi renovada em Dev. Os três formulários sincronizaram, e respostas, revisões, conclusões e pontos ficaram idênticos ao backup de 10/12, sem duplicação. [Evidência da reautorização](evidencias/REAUTORIZACAO_GOOGLE_2026_12_13.md)

Em 10/12 a homologação integrada com API e PostgreSQL reais confirmou 206/206 no VSTest, 47/47 no Playwright real, 54/54 no controlado, o ensaio de restauração em Test, a migration PointAwardOwner com FKs validadas e os dois retestes administrativos. Três defeitos e um aviso de segurança NuGet foram corrigidos. Dev persistente migrado com backup prévio. [Evidência da homologação](evidencias/HOMOLOGACAO_CLAUDE_2026_12_10.md)

Em 09/12 a cópia isolada confirmou a regressão integrada de 205 casos e o reteste do Day. Permanecem pendentes os dois percursos administrativos no navegador, a restauração documentada, a instalação do Vite corrigido e a demonstração persistente. [Evidência da continuidade](evidencias/CONTINUIDADE_2026_12_09.md)

## Auditoria da main em 8 e 9 de dezembro de 2026

Base conferida no GitHub em `0ed3009`. A branch local de auditoria corrige a recuperação transacional do Forms, o limite de resposta HTTP e a integridade do titular dos pontos. A homologação com PostgreSQL, o reteste C14 e a demonstração persistente continuam pendentes. [Inventário, testes e limitações](evidencias/AUDITORIA_MAIN_2026_12_08.md)

R29: último login conhecido e contas sem data no dashboard administrativo.
Home com aviso de vigência e acesso à renovação. Nove cenários de UI passaram
com API simulada; ver [resultados](evidencias/DAY_VIGENCIA_AGENDA.md).

Comunidade implementada com convite administrável, gate inicial, vigência e
10 pontos uma vez por aluno. Migrações e fluxo com PostgreSQL aguardam Test.

Em 06/12, o cadastro administrativo do Day passou a enviar a data de Brasília.
A importação de exercícios comuns verifica a vigência no instante do envio.
O agendamento persistente de vencimentos e a consulta administrativa foram implementados.
Validação integrada em PostgreSQL pendente. Ver [evidência](evidencias/DAY_VIGENCIA_AGENDA.md).

06/12/2026. O resultado de 171/172 do PowerShell normal foi informado por Arthur.
A investigação isolou a expiração da sessão no teste de acesso comercial. A
fixture foi corrigida e aguarda execução com PostgreSQL Test. Builds .NET e
frontend aprovados nesta sessão. Ensaio de restauração Test e indicador de
pontuação recente implementados, com validações parciais. O ambiente gerenciado
bloqueou Docker, conexões locais e escrita em `.git`. Consulte a
[evidência da retomada](evidencias/RETOMADA_INTEGRAL_2026_12_06.md) e a
[matriz dos 33 critérios](STATUS_DESENVOLVIMENTO.md).

Em 04/12/2026 avançaram catálogo I/II, acesso e progressão, turmas,
reuniões, avisos, ranking, vídeo local e infraestrutura financeira independente.
As duas migrações foram geradas, com builds e provas isoladas aprovados.
A validação no PostgreSQL e o versionamento seguem bloqueados. Consulte
[matriz e retomada](STATUS_DESENVOLVIMENTO.md).

Em 04/12/2026, foram implementados ledger de novas conclusões Google Forms,
saldo/extrato próprio e navegação Reconexão com Day na data de Brasília.
Builds e interface com fixtures passaram. Migração, testes no PostgreSQL e prova
Google real seguem pendentes. Consulte [estado atual e cobertura](STATUS_DESENVOLVIMENTO.md).

Atualização: 15/11/2026. T01 ACEITA; equipe de agentes aceita e integrada pelo PR #2.
T02 IMPLEMENTADO, VALIDADO_LOCAL e ACEITO por Arthur em 01/11/2026, considerando
a conferência manual e o diagnóstico/correções da ressalva de rede/favicon.
T03 IMPLEMENTADO, VALIDADO_LOCAL e ACEITO por Arthur em 01/11/2026,
após conferência manual aprovada e confirmação explícita do aceite.
Sem produção. T04 IMPLEMENTADO/VALIDADO_LOCAL e VALIDADO_INTEGRACAO nas
provas positivas A (04/11), nova resposta B (05/11), deduplicação e paginação real;
integração integral pendente, sem ACEITO.
T05+ não iniciadas.

## T04 — prova positiva real parcial; demais cenários pendentes

- 15/11/2026: [proposta A2](T04_A2_PROPOSTA.md) preparada a pedido de Arthur,
  aguardando autorização para regra prospectiva e, separadamente, históricos.
  Somente documentação alterada nesta rodada. Fila durável/corte persistido,
  revisão original/releitura individual, transação e concorrência descritos;
  before_link/unlinked/envios anteriores ao Inicial excluídos. Segurança revisou
  por leitura e apontou possível inversão de locks no caminho de falha existente,
  ainda não reproduzida. HTTPS frontend 5173 e API 5001/health/ready retornaram 200.
  Handoff delimita primeiro corte T05: ledger interno apenas para novas conclusões
  comuns elegíveis, sem autoria como gatilho ou crédito histórico implícito.
  [Evidência da preparação](evidencias/T04_A2_PREPARACAO.md).

- 14/11/2026: retomada conferida na branch `task/t04-forms-prova`, HEAD `b987241`,
  inicialmente limpa. Remoto consultado: main `56d4d92`, sem branch T04 publicada;
  cinco commits T04 somente locais. Worktree OAuth e orquestrador intocados.
  Builds passaram, integração isolada inicial 146/146, final 148/148 após reprodução
  A2, e 26 E2E distintos passaram
  (25/26 + reteste 1/1 após rate limit). Primeira suíte .NET contaminada pela
  preparação E2E prematura falhou 32/146; cleanup documentado e execução isolada
  corrigiram o procedimento. Seis migrações aplicadas, modelo EF sem divergência.
  Novo `node scripts/local.mjs verify-t04-dev` VALIDADO_LOCAL verifica demonstração
  e permissões com contas existentes, sem envio/sync; login/logout são os únicos POSTs.
  Dev Development restaurado em HTTPS 5173/5001, hashes preservados: 3 contas,
  2 vínculos, 3 Forms, 4 respostas/4 revisões e 1 conclusão inicial; B antiga unlinked.
  Prova inicial real continua a de 07/11, acompanhamento real somente após
  07/12/2026 01:27:46 Brasília; sem nova submissão/configuração Google ou aceite T04.
  A2 definido posteriormente por Arthur e reproduzido 2/2 em common/Day: resposta
  posterior ao envio inicial, mas importada primeiro, permanece before_initial.
  Sem correção/reparo histórico autorizado. Grant dev reauthorization_required;
  novas importações reais dependem de ação humana. C12/Day reais pendentes. Inspeção visual
  dev bloqueada pelo Computer Use/Firefox; testes Chrome ocorreram no Test.
  [Evidência desta rodada](evidencias/T04_RETOMADA_2026_11_14.md),
  [handoff T05, sem implementação](T05_HANDOFF.md).

- 07/11/2026: T04 versionada localmente em cinco commits na branch
  `task/t04-forms-prova` (backend/migrações, frontend, testes, scripts, docs), após
  sanitização de e-mails/links reais e auditoria de segredos. Push e Draft PR
  BLOQUEADOS: o repositório remoto é público, e a autorização exigia remoto privado.
  Versionar não é aceite integral.

- 07/11/2026: inicial real VALIDADO_INTEGRACAO no dev: uma resposta da conta A
  importada `associated`, uma conclusão ligada à revisão original, gate liberado,
  sync repetido idempotente, histórico e B antiga preservados. Acompanhamento
  liberado em 07/12/2026 01:27:46 (Brasília). Sem aceite integral.
  [Evidência](evidencias/T04_INICIAL_REAL.md).

- 07/11/2026: K1 corrigiu A1 (reavaliação associada agora registra conclusão única)
  e o texto A3; IMPLEMENTADO/VALIDADO_LOCAL com backend 146/146 e E2E 26 casos
  distintos. Instrumentos `t04-inicial-real/initial/v1` e
  `t04-acompanhamento-real-01/followup/v1` cadastrados no dev, dados anteriores
  preservados; nenhuma resposta enviada. Acompanhamento tem só 3 de 5 perguntas
  obrigatórias; Arthur decidiu manter assim nesta prova. A2 pendente.
  [Evidência](evidencias/T04_K1_A1_INSTRUMENTOS.md).

- Arthur aprovou conferência manual e deu ACEITE **apenas ao incremento P03–P06**:
  aluno com gate/rotas permitidas e admin preservado. T04 inteira não concluída/aceita.
  Próximo objetivo inicial/acompanhamento real preparado, sem mudança Google/dev.
  Reteste solicitado de calendário/abertura em Test com TimeProvider controlado:
  10/10 passaram (inclui guardas URL da classe), sem relógio/datas dev alterados.
  [Roteiro único](T04_INICIAL_ACOMPANHAMENTO_REAL.md),
  [evidência](evidencias/T04_INICIAL_ACOMPANHAMENTO_PREPARACAO.md). Dois Forms
  próprios ainda precisam ser criados/configurados por Arthur; nenhum fake cadastrado.

- Decisão posterior de Arthur: D27–D30 aprovam P03–P06 nesta versão. Gate definido;
  acompanhamento usa 30 dias de calendário Brasília/horário local, não720h; sem
  consulta própria/edição, conclusão única/extras preservadas; sem conciliação.
  P23/P24 isolam atraso/recorrência e horários excepcionais. Implementação/testes
  locais concluídos nesta rodada: regressão142/142+rollbacknovo1/1; UI fixtures7/7,
  E2E afetados16 casos distintos aprovados. QA/segurança aprovaram revisões por leitura.
  Dev migrado aditivamente para20261105234020; hashes históricos preservados.
  Zero conclusões/definições criadas no dev (proof não libera entrada). API aluno
  initial_not_configured/relato403; admin consultas200. Nenhuma prova Google nova
  inicial/acompanhamento, nenhuma conciliação/Day/T05. Demonstração disponível.
  [Execução vigente](T04_P03_P06_EXECUCAO.md). Referências antigas a decisões
  pendentes nos itens abaixo são histórico superado, não regras atuais.
  [Resultados e limites](evidencias/T04_P03_P06.md).

- Consolidação 05/11 20:10: Arthur conferiu positiva B, explicitamente sem aceite
  integral. Sonda Forms real pageSize1 percorreu quatro páginas [1,1,1,0], três
  respostas idênticas às importadas; admin limit1 percorreu três páginas [1,1,1].
  Hashes de contas/vínculos/owner/Form/respostas/revisões preservados, B antiga
  unlinked (uma pendência). Nenhuma configuração Google/novo envio/sync alterado.
  [Critérios vigentes](T04_CRITERIOS_CONSOLIDADOS.md),
  [Day não iniciado](T04_DAY_PROVA_REAL.md),
  [evidência](evidencias/T04_CONSOLIDACAO.md). C12 real/C13/C15 e contratos afetados
  P03–P06 pendentes; não tratar toda P06 como bloqueio de trabalho independente.

- 05/11 20:05 Brasília: nova resposta B posterior ao vínculo VALIDADO_INTEGRACAO
  positiva, exclusivamente B/v1/VERIFIED/cinco obrigatórias completas. Consulta
  e repetição synced/unchanged1, sem duplicação: três respostas/três revisões.
  A vínculo/resposta/revisão e B antiga intactos contra baseline pré-envio;
  B antiga continua unlinked/autor nulo (uma pendência). P06 não aprovada/executada;
  Day/T05 não iniciados. [Evidência atual](evidencias/T04_PROVA_B.md).

- 05/11 19:59 Brasília: vínculo humano B confirmado exclusivamente para o usuário
  local B, com candidata/used/google_linked auditados; dois vínculos distintos.
  A vínculo/resposta/revisão iguais aos hashes históricos; B preservada com uma
  revisão, ainda unlinked/autor nulo. Totais duas respostas/duas revisões.
  P06 NÃO aprovada e nenhuma conciliação executada. Form/owner/contas intactos;
  Day não iniciado. [Atualização de evidência](evidencias/T04_PROVA_B.md).
  A ausência de vínculo nos itens históricos abaixo foi resolvida pela ação humana.

- 05/11 19:49 Brasília: B real recebida/completa, importada unlinked/autor nulo.
  Dev não tem vínculo B: auditoria apenas oauth_started 04/11 e tentativa expired,
  sem google_linked. A intacta contra hashes históricos; duas respostas/duas
  revisões e reprocessamento sem duplicação. Form/owner/contas/vínculos preservados.
  Associação B NÃO validada; conciliação retroativa bloqueada por P06. Docker/API
  retomados sem recriar dados. Day não iniciado. [Evidência](evidencias/T04_PROVA_B.md).

- Continuação 04/11: 20 casos novos + duas regressões pertinentes passaram
  (6/6 + 14/14 + 2/2) no Test descartável: recovery com baseline/novo host, três páginas,
  B divergente, schema durante scan, v2, revisão antiga, HTTP/refresh, Day,
  cancelamento e concorrência.
  Não são provas Google reais. Revisão antiga divergente agora cifrada/pendente
  sem substituir latest. Dev contas3/vínculo1/owner1/form1/resposta1/revisão1 e
  hashes antes/depois iguais. [Evidência](evidencias/T04_RESILIENCIA_VERSOES.md),
  [classificação, roteiro único e P03–P06](T04_CENARIOS_RESTANTES.md).
  Sem nova resposta/configuração Google, vínculo alterado ou prova positiva repetida.

- Resultado atual 04/11 13:59:44 Brasília: uma resposta Google real/uma revisão,
  associada exclusivamente a A, t04-forms-prova v1, VERIFIED, cinco obrigatórias
  completas. Duas consultas reais synced/unchanged=1/pending=0, sem duplicação.
  Admin 200, anônimo 401, A/B 403. LastError null; vínculos, contas/senhas e
  snapshot preservados. Sessões fictícias de verificação encerradas ao final.
- Ajuste delimitado da precisão temporal Google testado 19/19, build passou e
  revisão estática de segurança aprovada. Reavaliação auditada, sem SQL de
  associação ou alteração de resposta. Limitação de edição não observada mantida.
- Pendentes: B/negativos, paginação, falhas, versões, retomada/escala e Day por
  link direto/virada; P03–P06 continuam abertas. Evidência atual e limites em
  [T04_PROVA_POSITIVA](evidencias/T04_PROVA_POSITIVA.md). T04 não concluída.
  Itens abaixo registram histórico anterior, superado onde houver resultado atual.

- Prova positiva priorizada em 04/11: Arthur retificou a conta esperada de A para
  o endereço com dois `o`. Vínculo atual conferido e preservado, criado por ação
  humana às 13:40:49 Brasília. API/UI 200 HTTPS, owner autorizado, Form v1 ativo
  e snapshot VERIFIED/cinco obrigatórias. Baseline da consulta 13:43:56 vazio,
  sem erro, zero importações/pendentes/revisões. Aguardando UMA submissão humana;
  nenhum teste/configuração repetido ou vínculo alterado nesta etapa. Evidência
  [T04_PROVA_POSITIVA](evidencias/T04_PROVA_POSITIVA.md).

- Correção A executada em 04/11 após aprovação: CLI testada (21/21 foco; regressão
  anterior ao último teste extra 92/92), revisada por segurança/QA. Baseline Google
  atual às 13:28:25 Brasília com zero respostas e backup recuperado por novo vault
  DPAPI antes da remoção. Exatamente um vínculo errado removido, sessão A revogada,
  nenhum pending existente para invalidar; histórico mantido e auditado uma vez.
- Verificações pós-operação preservaram contas/senhas/perfis, B/outros vínculos,
  proprietário autorizado, Form/versão/snapshot, relatos, auditoria e volume/config
  dev. Zero respostas/revisões antes/depois. Backup/chave privados/ignorados.
  API Google dev e UI reiniciadas com HTTPS 200; aguarda A autenticar Google correto
  e conferir candidata antes de confirmar. Nenhuma nova confirmação automática.

- Em 04/11, Arthur aprovou preparar/testar/executar a correção pontual A apenas
  no dev. Utilitário e testes em preparação, revisão de segurança em andamento.
  Serviços inicialmente desligados; Docker existente/bancos iniciados preservando
  volume. Preflight dev: três contas, zero importações/revisões, vínculo errado A
  presente, owner autorizado. Baseline Google atual e backup recuperável ainda
  serão exigidos antes da remoção. Vínculo ainda intacto nesta preparação.

- Retomada em 04/11 após limite: procedimento pontual de correção de A revisado
  por segurança, com ajustes incorporados e sem bloqueador conceitual. Documento
  [T04_CORRECAO_VINCULO_DEV](T04_CORRECAO_VINCULO_DEV.md) pronto para aprovação;
  utilitário ainda não implementado/testado e vínculo não alterado. Dados de
  02/11 são históricos; execução dependerá de baseline e guards atuais. Próximo
  passo é apresentar procedimento para aprovação, conforme pedido explícito de Arthur.

- Arthur confirmou que A deve usar o endereço inicialmente informado, diferente
  do vínculo efetivo por um `o`, e pediu procedimento antes da alteração.
  [Proposta pontual dev](T04_CORRECAO_VINCULO_DEV.md) preparada, não executada,
  aguardando aprovação específica. Leitura às 15:55:01 Brasília: zero importações,
  owner autorizado, Form ativo, vínculo A intacto. Não modificar só e-mail/sub.

- Investigação A em 02/11: endereço persistido tem um `o` extra no fim da parte
  local em relação ao informado (30 vs 29 caracteres). API direta e proxy retornam
  exatamente SQL para o mesmo userId e linkedAt; módulo servido lê state.email sem
  hardcode, no-store/TLS conferidos. OIDC aplica somente minúsculas após validação.
  DOM da aba de Arthur não acessível pela ferramenta; não foi alegada leitura dela.
  Vínculo intacto; aguardando confirmar endereço esperado correto ou autorizar
  planejar correção específica. Nenhum envio. Detalhes na evidência T04.

- Vínculo A real registrado em 02/11 às 15:32:45 Brasília; auditoria de candidata
  validada e confirmação, tentativa usada/conteúdo temporário limpo. Conferência
  encontrou divergência entre e-mail Google retornado e conta A informada; não é
  caixa/espaço nem as outras contas previstas. Cenário A pendente de confirmação
  humana da conta efetiva, sem redefinir vínculo/normalizar alias ou decidir P06.
  Zero importadas/pendentes; não avançar para envio ainda. Evidência sanitizada T04.

- Baseline real confirmado em 02/11/2026: catálogo `t04-forms-prova` v1 proof ativo,
  ID correto, coleta VERIFIED e cinco perguntas obrigatórias. Varredura completa
  Google às 15:01:37 e consulta concluída às 15:02:01 Brasília; zero respostas
  externas nesse instante, zero importadas/pendentes/revisões, LastError null e
  nenhum evento de falha/quarentena. Conferência DB/auditoria às 15:05:21 Brasília.
  Prova real parcial de proprietário/estrutura/baseline, sem aceite global ou
  associação A/B comprovada. Próximo passo: vínculos de A/B antes de qualquer envio.
  [Evidência sanitizada](evidencias/T04_IMPLEMENTACAO.md).

- Atualização mais recente em 02/11: proprietária `authorized` confirmada em leitura
  do dev; catálogo ainda vazio e zero respostas importadas. Chave técnica definida
  para o primeiro cadastro: `t04-forms-prova`, versão 1, tipo proof. ActivityId é
  chave lógica no registro, sem cadastro separado prévio. Arthur continuará pela
  UI; baseline Google e prova A/B ainda pendentes. Detalhes na documentação operacional.

- Correção após erro de confirmação em 02/11/2026: todas as tentativas anteriores
  estavam expiradas; proprietária ainda não efetivada. Frontend agora distingue
  `attempt_unavailable`, mostra prazo Brasília e remove botão vencido. Backend/TTL
  de dez minutos preservados. Build passou; QA 4/4 foco Google (dois novos simulados),
  sem integração real comprovada. Dev restaurado após testes isolados; aguarda nova
  autorização e confirmação no prazo, sem envio de respostas ainda.

- Atualização após relato de autorização em 02/11/2026: conferência somente de
  estados no dev encontrou duas tentativas owner `candidate`, sem autorização
  proprietária efetivada e catálogo vazio. Retorno OAuth chegou; confirmação local
  explícita ainda pendente. Solicitado clicar Confirmar conta Google e verificar
  estado Autorizada; nenhuma leitura Forms/submissão realizada pelo agente.
- Arthur reiterou fidelidade obrigatória a
  https://arthurcarvalho0001.github.io/Reconexao/ . Referência de fonte e diferenças
  documentadas em [REFERENCIA_VISUAL](REFERENCIA_VISUAL.md). Interface atual
  provisória, sem aceite de fidelidade. Fonte pública consultada pelo GitHub;
  navegador/leitor da página indisponíveis, sem comparação visual renderizada.

- Situação atual em 02/11/2026: OAuth aluno/proprietária, callbacks/correlação,
  confirmação de vínculo, vault DPAPI, importador/worker, snapshots/revisões/quarentena,
  API administrativa, UI e launcher local implementados. Sem pontos, 3FM ou gate
  presumido. Operação real em [T04_FORMS_EXECUCAO](T04_FORMS_EXECUCAO.md).
- Arthur confirmou clientes recriados/anteriores invalidados e flags manuais do
  Form, com nenhuma resposta enviada. Projeto/callbacks/estrutura/ignore dos JSONs
  conferidos tecnicamente sem valores; consentimento Google e baseline API pendentes.
- Build .NET zero avisos/erros; 20/20 Google e 72/72 total, repetidos 72/72 após
  corrigir DI do vault. Build frontend passou. QA: 15/15 regressões + 2/2 Google
  Chrome, estes com integração Google desabilitada. TLS navegador sem bypass passou.
- Migrações aditivas `20261102162303_GoogleFormsIntegration` e
  `20261102162610_GoogleOAuthCorrelation` validadas em test e aplicadas em dev:
  3→5 migrações, mesmo container/volume/arquivo de senha, relatos preservados.
  `auth-seed` explícito preservou A/admin e acrescentou B fictício para prova A/B;
  sem reset de senhas ou concessão comercial. Dev tem três contas fictícias.
- Demonstração Development/dev persistente: https://localhost:5173 com
  `node scripts/local.mjs api-google` e Vite. Owner ainda not_authorized, aluno
  sem vínculo. Próximo passo é autorização manual da proprietária no navegador,
  aguardando confirmação de Arthur antes da prova e sem enviar Form agora.
- Segurança revisou/corrigiu relay OAuth, revalidação concorrente da sessão,
  revogação/refresh e isolamento de configurações. QA revalidou teste de logout.
  Evidências reais, falhas ambientais/DI e limites em
  [T04_IMPLEMENTACAO](evidencias/T04_IMPLEMENTACAO.md). Varredura inteira transacional,
  sem cursor durável por página. C13/C15 e P03–P06 continuam pendentes.

- Histórico da triagem em 02/11/2026: implementação inicialmente não iniciada por condição
  de segurança explícita do novo pedido: falta confirmação da invalidação da
  credencial OAuth anteriormente exposta. JSONs locais inspecionados sem exibir
  valores; callbacks/projeto/estrutura/ignore conferidos. Os nomes informados não
  existem; há dois arquivos de download originais. PEM válido para localhost,
  mas `dev-certs --check` não encontrou certificado no armazenamento consultado;
  TLS em execução não validado. Form ID/link e configuração ainda pendentes.
  [Triagem de implementação](evidencias/T04_IMPLEMENTACAO.md). Sem uso das
  credenciais, alteração de código ou prova real nesta retomada.

- Em 01/11/2026, `main` limpa conferida exatamente em
  `56d4d92d6cebe2e53a42734e2f24f3acd3972e50`, merge PR #4/T03 integrado.
  Criada `task/t04-forms-prova`, sem commit, push ou merge nesta preparação.
- [Plano e configuração](T04_FORMS_PROVA.md): comparação Apps Script/Forms API,
  recomendação de consulta autenticada com reconciliação, vínculo OIDC separado
  do consentimento proprietário e callbacks localhost propostos, ainda inexistentes.
- Em 01/11/2026, preparação apenas documental, sem código, fixtures, migração, mudança nas contas
  Google, serviços publicados ou demonstração nova. Não IMPLEMENTADO,
  VALIDADO_LOCAL funcional, VALIDADO_INTEGRACAO ou ACEITO para T04.
- Prova real NÃO EXECUTADA: depende de consentimento no navegador e validação API.
  P03–P06 continuam abertas; C13 exige
  prova de restrição pelo link Google, incluindo fechamento nativo por data/hora.
- Especialistas pesquisador/backend e segurança/QA acionados em dois pares de
  leitura; resultados e limitações em [evidência](evidencias/T04_PREPARACAO.md).
  Nenhum especialista editou arquivos. T05/pontos/3FM fora do escopo.

## T03 — relatos privados

- Branch `task/t03-relatos`, criada da main limpa e conferida em
  `27c4a865d3dda0748247221d6cfe15fb80d81216` (PR #3/T02 integrada).
- Envio opcional na Home autenticada do aluno; autor da sessão, data/hora UTC do
  servidor, 1 a 1.000 valores escalares Unicode. Emoji simples conta 1; componentes
  combinantes/ZWJ contam separadamente; CRLF/CR normalizados para LF, sem trim/NFC.
- Aluno não consulta histórico próprio/terceiros. Todos os admins consultam autor,
  data/hora e texto, por cursor estável de data/ID. Sem pontos, resposta, edição,
  exclusão ou rascunho em localStorage. P03/gate inicial e P11/retenção seguem pendentes.
- Migração aditiva `20261101200219_PrivateReports`, CHECK de tamanho, FK Restrict e
  índice de paginação; test isolado, sem alteração de credenciais/contas dev.
- Backend/banco definiram contrato/modelo; backend implementou primeiro, frontend
  depois do handoff. 52/52 integração .NET reportados pelo backend, 4/4 E2E relatos
  e 2/2 regressões de sessão pelo frontend; smoke adicional em test aceitou 1.000
  emojis e conferiu layout aluno/admin a 390px. Build .NET/frontend passaram.
- Evidência [T03](evidencias/T03_RELATOS.md), contratos e execução local atualizados.
  Aceite restrito à T03 local, sem publicação/validação de fornecedor externo.
- QA e segurança separados concluíram revisão estática sem bloqueador fundamentado;
  observações documentais incorporadas. Migração dev 2→3 aplicada depois de test;
  mesmo container/volume/dados e arquivos de senhas confirmados por digests.
  Demonstração Development em https://localhost:5173 com as contas anteriores.
- Fechamento autorizado com `feat(t03): implementar relatos privados do aluno`,
  fetch, push sem force e PR para main. Sem merge ou início T04. P03/P11 pendentes.
  Testes executados pelos implementadores/principal e revisões estáticas de QA/
  segurança permanecem distinguidos na evidência; limite do backend foi após handoff.

## T02 — autenticação e sessões

- Branch `task/t02-autenticacao-sessoes`, base main `6c406d4`; árvore inicialmente limpa.
- Identity 10.0.13, perfis aluno/admin, login/logout, cookie seguro, CSRF, sessão
  revogável por requisição e login concorrente serializado no PostgreSQL.
- Recuperação por adapter de e-mail LOCAL_SIMULADO em arquivos ignorados dev/test;
  pedido não revoga, reset válido revoga; token expira em 30 minutos e não é reutilizável.
- Bootstrap admin por CLI e fixtures A/B/admin explícitas; nenhum cadastro público,
  promoção pelo navegador, Google verificado fictício ou seed automático no startup.
- Migração `20261101180858_AuthenticationSessions` aplicada e testada somente no
  banco test descartável na primeira validação. Na complementação de demonstração
  autorizada em 01/11/2026, aplicada também ao dev existente, sem limpeza/recriação.
  Mesmo container/volume e dados anteriores preservados.
- Demonstração manual: Development/dev persistente em https://localhost:5173,
  `admin@example.test` (admin) e `aluno.a@example.test` (aluno). `auth-demo` explícito
  e idempotente, senha local estável/ignorada, proibido em produção. Principal deve
  informar as credenciais fictícias diretamente na resposta final conforme AGENTS.
  Test focal 1/1 e dois logins/perfis/autorização/logout Chrome dev passaram;
  suite completa não foi repetida nesta complementação.
- Resultados: build .NET sem avisos/erros; 24/24 integração PostgreSQL real, incluindo
  migração em test recriado; build TypeScript/Vite e 8/8 Chrome E2E, incluindo aluno,
  admin, revogação, recuperação e regressão T01. Primeiro bootstrap em test vazio e
  recusa da repetição comprovados por CLI com credenciais transitórias não exibidas.
- Segurança revalidou duas correções (resposta de recuperação e headers); QA revalidou
  a correção da corrida visual de sessão atrasada, coberta por E2E com resposta real.
  Evidência em [T02](evidencias/T02_AUTENTICACAO.md); reprodução em
  [EXECUCAO_LOCAL](EXECUCAO_LOCAL.md), contratos em [CONTRATOS_API](CONTRATOS_API.md).
- Aceite explícito de Arthur registrado na evidência T02. Não é VALIDADO_INTEGRACAO
  de e-mail/Google. E-mail real depende de
  fornecedor/T08; Google de T04; bloqueio inicial depende de P03. Nenhuma regra
  comercial, fórmula 3FM ou acesso financeiro implementado nesta entrega.
- Fechamento autorizado com `feat(t02): implementar autenticacao e sessoes revogaveis`,
  fetch, push sem force e PR para main. Sem merge, contratação, produção ou início T03.
- Ressalva DevTools: 401 sem sessão é esperado e tratado; entrada atual não usa
  StrictMode. Consultas adicionais reproduzidas por foco e antigo polling de 30s.
  Polling agora só autenticado; foco continua revalidando. Favicon SVG com R existente
  referenciado explicitamente. Cinco testes afetados passaram; não repetida suite toda.

## Fundação e histórico anterior

- Branch da implementação T01: `task/t01-fundacao`; criada exatamente de
  `6e2fe6657a0edb580b01d284995810701162acf7`, commit aprovado da T00.
- Branch T00 `task/t00-alinhamento-tecnico` preservada. Fechamento T01 autorizado por
  Arthur com a mensagem `feat(t01): criar fundacao local do Reconexao`; hash consultável
  no histórico Git e informado na resposta final. Sem push ou merge.
- T00: ACEITA documentalmente; base e ajuste Compose registrados no ADR-0001.
- T01: IMPLEMENTADO, VALIDADO_LOCAL e ACEITO em 31/10/2026; aceite restrito à fundação.
- Stack executada: SDK 10.0.402, ASP.NET 10.0.13, EF Core 10.0.13, provider/driver
  Npgsql 10.0.3, React 19.3.1, TypeScript 5.9.3, Vite 7.3.7, Node 24.22.2/npm 11.19.1.
- Docker 29.9.2, Compose 5.6.1, desktop-linux. CLI por caminho completo da instalação
  em LOCALAPPDATA/Programs/DockerDesktop/resources/bin; sem reinstalação ou PATH global.
- PostgreSQL real 18.6-bookworm no digest aprovado, PGDATA /var/lib/postgresql/18/docker.
  Dev: volume persistente reconexao-dev_dev_data e loopback 55432. Test: tmpfs/banco/
  usuários/secrets separados e loopback 55433. Isolamento e persistência verificados.
- Código da T01: API/health e GET foundation, contexto/migração marcador estático, tela inicial
  com sucesso/falha/retry. Sem login, contas, perfis, sessões, Forms, pontos ou pagamentos.
- Testes reais: .NET 9/9 em PostgreSQL descartável, repetidos após recriar só testes;
  Chrome E2E 3/3 com API real e 1/1 com API realmente parada. Build .NET 0 avisos/erros,
  frontend TypeScript/Vite passou, NuGet locked restore passou, npm audit produção 0.
- Revisões: agentes QA e segurança separados, em paralelo, somente leitura. Dois achados
  baixos corrigidos: assert de dados na persistência e senha fora argv do bootstrap psql.
  Ambos conferiram as correções; retestes operacionais foram executados pelo principal.
- Falhas anteriores e correções: npm/cache/certificado bloqueados no sandbox, acessos
  autorizados; EF patches divergentes, tipo CA, flags PFX, exceção EF encapsulada,
  inspeção tmpfs e aspas SQL corrigidos com retestes. Não apagar essas evidências:
  docs/evidencias/T01_FUNDACAO.md contém resultados e limitações.
- Credenciais: geradas só em local-data e ignoradas; .env só referências a secrets;
  API recebe conexão no ambiente do processo. Nenhum valor em Git/prompts/docs.
- Integrações: somente banco local real. Sem fornecedor externo ou adapter fake.
- Fórmula oficial 3FM/fornecedores continuam pendentes. P03/P04/P06/P08/P19–P22 e
  demais pendências por módulo preservadas; P01 resolvida na T00.
- Próximo passo no fechamento T01: T02 somente quando solicitada; autorizada e executada
  posteriormente conforme registro acima.
  API/Vite e bancos locais disponíveis; parada documentada.
- Reprodução: docs/EXECUCAO_LOCAL.md; evidência T01 e capturas sanitizadas em
  docs/evidencias/media. Não marcar T04/T07/T09 prontos com mocks.

## Estados e histórico

### Preparação de agentes — 31/10/2026

- Branch atual: `task/preparar-agentes`, criada de `main` em `69e8cec`.
  `git fetch origin` confirmou merge remoto da T01 (PR #1), com T00 `6e2fe66`
  e T01 `73437ad` no histórico. A main local estava em `8d01736`; foi avançada
  por referência até a main remota conferida, sem criar merge/commit nesta tarefa.
  O diretório de trabalho estava limpo antes da preparação.
- Configuração IMPLEMENTADA: backend, frontend, banco, devops, QA e segurança;
  pesquisador preservado. Limite de dois subagentes e um implementador editando por vez.
  Fluxo: [FLUXO_AGENTES.md](FLUXO_AGENTES.md).
- Cliente: `codex-cli 0.164.0-alpha.11.1`, da extensão VS Code
  `openai.chatgpt-26.1021.22027-win32-x64`. Configuração nativa estrita passou;
  novo processo local reconheceu os sete papéis no catálogo do prompt.
- Delegações reais da sessão anterior: QA, segurança e pesquisador, em grupos de no máximo
  dois, somente leitura. Definições atualizadas foram lidas explicitamente;
  isso não prova recarga automática no chat anterior ou no atual.
- Backend/frontend/banco/devops: tentativas na sessão anterior retornaram
  `unknown agent_type`. Na retomada de 31/10/2026, os quatro tipos exatos foram
  reconhecidos e executados: `/root/validar_backend`, `/root/validar_frontend`,
  `/root/validar_banco` e `/root/validar_devops`, em dois pares, com respostas finais
  aguardadas. Somente inspeção de autenticação futura, telas/API, contexto/migrações/
  isolamento e scripts/Compose; nenhuma edição pelos agentes ou início T02.
- Preparação IMPLEMENTADA, VALIDADO_LOCAL e ACEITO por Arthur em 31/10/2026,
  com a mensagem: “Aceito a preparação da equipe com base nas delegações reais
  registradas.” Bloqueio dos quatro resolvido. Não é VALIDADO_INTEGRACAO. QA, segurança
  e pesquisador mantêm provas históricas, sem nova execução neste chat. Sete TOML e
  config preservados por SHA256; sem mudança de permissões ou fallback genérico.
  Erros de leitura de caminhos Compose `.yml` foram corrigidos para `.yaml`; consulta
  opcional a `.github` inexistente falhou. Mensagens exatas e limites na evidência.
- Evidência: [PREPARAR_AGENTES](evidencias/PREPARAR_AGENTES.md). Fechamento autorizado
  com `chore: configurar e validar equipe de agentes`, fetch, push sem force e PR
  para main. Sem alteração funcional, teste da aplicação, início T02, merge ou produção.

IMPLEMENTADO, VALIDADO_LOCAL, VALIDADO_INTEGRACAO e ACEITO são estados distintos.
No fechamento T01 não havia testes de autenticação/admin/aluno; os da T02 constam
acima. Fornecedores, backup/restore e produção não foram validados nesta entrega.
Inspeção visual inicial usa referência textual, sem snapshot oficial P18. Não resolver
pendências de negócio para avançar módulos. Novo chat deve ler este arquivo antes de agir.

A máquina foi informada preparada por Arthur; T00 inicialmente encontrou Docker fora
do PATH e depois confirmou instalação por usuário/Engine com escalonamento autorizado.
Política Restricted do PowerShell e confiança global de certificados foram preservadas.
Após recriar o banco dev, uma conexão antiga do pool pode retornar 503 na primeira
consulta; UI permite repetir. E2E de sucesso aguarda prontidão real com limite de 15s,
e passou também imediatamente após nova recriação. Falha inicial e reteste registrados.

## Formulários nativos — missão D32 de 13/12/2026

Em desenvolvimento na branch isolada `feat/native-forms-platform`, base main `1fb907f`. A dependência Google exclusiva é substituída para novos instrumentos; integração/histórico existentes preservados. Baseline atual passou 206/206 no PostgreSQL Test. Implementação, provas e riscos concorrentes do PR #12 estão na [evidência](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md); requisitos consolidados em [FORMULARIOS_NATIVOS](FORMULARIOS_NATIVOS.md). Sem aceite ou produção.
