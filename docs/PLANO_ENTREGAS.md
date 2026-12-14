# Linha de entregas

D33 — ordem posterior de Arthur: retirar integralmente a operação Google Forms e OAuth dedicado. Plataforma exclusivamente nativa; tabelas/migrações/evidências anteriores são arquivo histórico, não integração ativa. Esta decisão substitui orientações de coexistência/pausa/sync abaixo. Remoção IMPLEMENTADA/VALIDADO_LOCAL em14/12: backend175/175, regressão navegador44/44, nativos reais6/6, controles30/54/10; builds e schema/histórico preservados. [Evidência D33](evidencias/RETIRADA_FORMS_D33.md).

13/12/2026 — D32 IMPLEMENTADO / VALIDADO_LOCAL: gerenciador nativo, editor, preenchimento, categorias,3FM e coexistência Google. Build limpo;277/277 .NET,47/47 regressão Playwright anterior,54/54 catálogo controlado,30/30 nativos controlados e6/6 nativos reais. Migrations limpa/upgrade18 e Dev persistente preservado com backup. Publicado no [PR#13](https://github.com/ArthurCarValho0001/ReconexaoSistem/pull/13), draft para revisão. Sem aceite ou produção; instrumento/matriz/vetores oficiais e integração PR#12 pendentes. [Evidência final](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md).

Em 10/12 a homologação integrada com API e PostgreSQL reais confirmou 206/206 no VSTest, 47/47 no Playwright real, 54/54 no controlado, o ensaio de restauração em Test, a migration PointAwardOwner com FKs validadas e os dois retestes administrativos. Três defeitos e um aviso de segurança NuGet foram corrigidos. Dev persistente migrado com backup prévio. [Evidência da homologação](evidencias/HOMOLOGACAO_CLAUDE_2026_12_10.md)

Em 09/12 a cópia isolada confirmou a regressão integrada de 205 casos e o reteste do Day. Permanecem pendentes os dois percursos administrativos no navegador, a restauração documentada, a instalação do Vite corrigido e a demonstração persistente. [Evidência da continuidade](evidencias/CONTINUIDADE_2026_12_09.md)

A auditoria de 08–09/12 revisou C01–C33 e inventariou as 72 rotas. A próxima validação integrada deve aplicar PointAwardOwner em Test, verificar dois importadores concorrentes, repetir C14 e executar as suítes .NET e Playwright com a API real. O banco persistente de demonstração depende da aprovação da migração em Test. [Evidência](evidencias/AUDITORIA_MAIN_2026_12_08.md)

T11/R29: contagens de último login antigo e de histórico desconhecido implementadas.
T08/C31: aviso de vencimento também disponível na Home do aluno. Prova integrada pendente.

R13 implementado no catálogo de funcionalidades da plataforma: administração do
convite da comunidade e abertura pelo aluno com pontuação única. Regressão real
de banco pendente. Ver [evidência](evidencias/DAY_VIGENCIA_AGENDA.md).

T04/T08/T12, 06/12: cadastro administrativo do Day por data, validação temporal
de exercícios comuns e agenda de vencimentos implementados. Aplicação da migração
em Test, regressão PostgreSQL e entrega dos e-mails permanecem pendentes.
Ver [evidência](evidencias/DAY_VIGENCIA_AGENDA.md).

06/12/2026. T05/T06/T07: teste de concessão, catálogo e vigência corrigido na
fixture e compilado. T11: indicador administrativo de 30 dias sem pontuação
implementado. T12: ensaio de restauração lógico para Test implementado, com
validação simulada do fluxo. Ainda aguardam integração no ambiente normal do
Windows. Ver [evidência](evidencias/RETOMADA_INTEGRAL_2026_12_06.md).

04/12/2026: T05/T06/T07/T09/T11 têm incrementos implementados de pontos, catálogo,
operação e finanças. T08 teve entrega de PDF protegido. A
[matriz de critérios](STATUS_DESENVOLVIMENTO.md) registra validação e pendências
por cenário. Os estados históricos abaixo representam as datas indicadas.

Status em 14/11/2026: T00 ACEITA documentalmente por Arthur, base aprovada com Docker
Compose; T01 ACEITA por Arthur após evidências e conferência manual da tela local;
T02 e T03 IMPLEMENTADO, VALIDADO_LOCAL e ACEITO por Arthur; T04 com implementação
local VALIDADO_LOCAL, provas Google parciais A/B/inicial/paginação, sem aceite
integral. Acompanhamento real aguarda 07/12/2026 01:27:46 Brasília; C12/Day reais
pendentes. T05–T13 A FAZER; [handoff T05](T05_HANDOFF.md) preparado.
Não é cronograma em dias; preservar o prazo já acordado
sem prometer durações inventadas.

| ID | Entrega | Dependência | Prompt |
|---|---|---|---|
| T00 | Alinhamento tecnico | Nenhuma | [Abrir](../prompts/00_INICIAR.md) |
| T01 | Fundacao executavel | T00 aprovada | [Abrir](../prompts/01_FUNDACAO.md) |
| T02 | Autenticacao e sessoes | T01 | [Abrir](../prompts/02_AUTENTICACAO.md) |
| T03 | Relatos completos | T02; confirmar P03 para gate final | [Abrir](../prompts/03_RELATOS.md) |
| T04 | ARQUIVO: integração externa retirada por D33 | Histórico preservado; não executar antigos roteiros | [Histórico](../prompts/04_FORMS_PROVA.md) |
| T05 | Ledger e progressao | T02; contrato T04; P03 para gate final | [Abrir](../prompts/05_PONTOS.md) |
| T06 | Conteudos, lives e turmas | T02/T05; T04 para vinculos de atividades | [Abrir](../prompts/06_CONTEUDOS_TURMAS.md) |
| T07 | Compra, ativacao e reversao | T02/T05; gateway aprovado para parte real | [Abrir](../prompts/07_CHECKOUT.md) |
| T08 | Materiais e emails | T02/T06/T07; fornecedores aprovados para real | [Abrir](../prompts/08_ARQUIVOS_EMAIL.md) |
| T09 | Upload e progresso de video | T05/T06; fornecedor de video aprovado | [Abrir](../prompts/09_VIDEOS.md) |
| T10 | 3FM e editor parametrizado | T04/T05; especificacao oficial P08 | [Abrir](../prompts/10_3FM.md) |
| T11 | Paineis e acabamento | T03/T05/T06; T10 para resultados reais | [Abrir](../prompts/11_PAINÉIS_UX.md) |
| T12 | Seguranca e homologacao | Entregas funcionais anteriores e integracoes reais | [Abrir](../prompts/12_HOMOLOGACAO.md) |
| T13 | Publicacao e handover | T12 aprovada; autorizacao de publicacao | [Abrir](../prompts/13_ENTREGA.md) |

## Sequência e paralelismo

Preparação transversal de agentes em `task/preparar-agentes` (base main `69e8cec`):
configuração IMPLEMENTADA, prova de delegação VALIDADO_LOCAL e preparação ACEITA por
Arthur em 31/10/2026 com base nas delegações reais registradas. QA/segurança/pesquisador
executados na preparação; backend/frontend/banco/devops executados no novo chat de
31/10/2026 pelos tipos exatos, em pares, com retornos somente de leitura aguardados.
Bloqueio anterior `unknown agent_type` resolvido. Sem início T02 ou mudança
de dependências. Fluxo em [FLUXO_AGENTES.md](FLUXO_AGENTES.md), resultados e limitações
na [evidência](evidencias/PREPARAR_AGENTES.md). Commit, push sem force e abertura de PR
para main autorizados; merge e início T02 não autorizados nesta tarefa.

T00 aprova a base; T01 cria aplicação. T02 precede dados privados. T04 deve ocorrer cedo; provas reais podem exigir configuração externa. T03 e investigação T04 podem avançar isoladas após T02. T05 usa o contrato de conclusão. T06/T07 podem se dividir só com contratos e worktrees separados. T10 aguarda fórmula oficial; não deve travar catálogo/relatos. T12/T13 exigem integração real e autorização de publicação.

## Portas de conclusão

- IMPLEMENTADO: código existe.
- VALIDADO_LOCAL: testes locais reais passaram.
- VALIDADO_INTEGRACAO: fornecedor real/sandbox validado quando aplicável.
- ACEITO: critérios e evidências revistos por Arthur/cliente.

Nenhuma entrega de integração vira ACEITA se apenas o adapter fake funciona. Cada tarefa gera evidência sanitizada e atualização do estado. Não avançar sobre falha bloqueante; continuar partes independentes.

## T00 - Alinhamento tecnico
- Estado: ACEITA documentalmente em 31/10/2026; base aprovada por Arthur com ajuste
  Docker Compose. Docker/manifesto conferidos; sem implementação da aplicação ou início T01.
- Artefatos: [ADR-0001](adr/0001_STACK_PROPOSTA.md), [inventário](INVENTARIO_T00.md),
  [evidência](evidencias/T00_ALINHAMENTO.md) e triagem por módulo em PENDENCIAS.md.
- Dependências: Nenhuma.
- Trabalho: Ler documentos consolidados, identificar conflitos e revisar ferramentas locais. Apresentar stack, identidade, banco local e estrutura; registrar ADR-0001 para aprovacao. Nao implementar a aplicacao antes da aprovacao da base. Separar requisitos pendentes de escolhas tecnicas rotineiras.
- Saída: Inventario local e ADR proposto/aprovado por Arthur; pendencias por modulo; plano sem regras antigas.

## T01 - Fundacao executavel
- Estado: ACEITO por Arthur em 31/10/2026, com base nas evidências registradas e na
  conferência manual da tela local. Build, PostgreSQL e testes locais executados;
  revisões QA/segurança concluídas com dois achados baixos corrigidos/retestados.
  Sem implementação T02+; não equivale à homologação de integrações futuras.
- Evidência: [T01](evidencias/T01_FUNDACAO.md). Branch `task/t01-fundacao`, base
  T00 `6e2fe66`; fechamento autorizado com o commit
  `feat(t01): criar fundacao local do Reconexao`, sem push ou merge.
- Dependências: T00 aprovada.
- Trabalho: Criar frontend/backend/banco da stack aprovada, health e primeira migracao de teste. Fixar versoes e lockfiles. Configurar segredos locais, testes e comandos PowerShell reproduziveis. Entregar tela inicial simples com referencia visual, nao todos os modulos. Sem pagamento ou Forms reais obrigatorios nesta etapa.
- Saída: Build e testes executados; PostgreSQL descartavel funciona; frontend chama API; EXECUCAO_LOCAL preenchido e verificavel.

## T02 - Autenticacao e sessoes
- Estado: IMPLEMENTADO, VALIDADO_LOCAL e ACEITO por Arthur em 01/11/2026; não homologação
  de integração externa. Branch `task/t02-autenticacao-sessoes`, base main `6c406d4`.
- Conferência manual aprovada com ressalva por Arthur: consultas 401 anônimas e
  favicon investigados; polling anônimo retirado, favicon corrigido, cinco cenários
  afetados passaram. Arthur confirmou o aceite considerando essas correções;
  401/403 preservados.
- Evidência: [T02](evidencias/T02_AUTENTICACAO.md). Identity/cookie/CSRF, perfis,
  revogação e recuperação local, bootstrap e fixtures explícitas. Build .NET sem
  avisos/erros, 24/24 integração PostgreSQL real e 8/8 Chrome E2E; build frontend passou.
  Migração validada em test descartável e depois aplicada ao dev existente para
  demonstração autorizada, sem limpar/recriar dev. Admin/aluno fictícios estáveis,
  provisionamento explícito; teste focal 1/1 e dois logins Chrome dev confirmados.
  Commit, push sem force e PR de fechamento autorizados. Sem fornecedor real,
  merge, publicação ou início T03. Google T04, e-mail T08 e gate P03 pendentes.
- Dependências: T01.
- Trabalho: Implementar identidade segura, perfis, login/logout, recuperacao com adapter de email local e sessao revogavel; novo login encerra a anterior. Bootstrap admin controlado, contas ficticias A/B/admin. Google vinculado sera completado em T04, sem forjar validacao. Inicial gate so quando P03 definido.
- Saída: C05/C06; falhas de login/recuperacao tratadas; aluno nao atribui perfil; fake email so dev/test.

## T03 - Relatos completos
- Estado: IMPLEMENTADO, VALIDADO_LOCAL e ACEITO por Arthur em 01/11/2026 após
  conferência manual e confirmação explícita. Branch
  `task/t03-relatos`, base main `27c4a865`; não inicia T04.
- Evidência: [T03](evidencias/T03_RELATOS.md). Envio privado opcional do aluno,
  validação Unicode coerente, consulta de todos os admins com cursor estável,
  confirmação sem histórico/pontos/edição/exclusão. Integração PostgreSQL test e
  E2E reais; limites, logs, CSRF, XSS, privacidade e regressão de sessão cobertos.
- P03 e P11 preservadas; não há gate ou retenção automática. Demonstração dev
  persistente usa contas/senhas estáveis; migração sem limpar/recriar banco.
- Commit, push sem force e PR para main autorizados; não merge ou início T04.
  Resultados de testes e revisões estáticas não são equivalentes e estão separados
  na evidência, incluindo o limite do backend após entrega dos arquivos/resultados.
- Dependências: T02; confirmar P03 para gate final.
- Trabalho: Implementar tela de envio, API e persistencia de relatos ate 1000 caracteres. Sem historico do aluno, pontos ou resposta admin; todos admins consultam autor/data/texto, com paginacao. Preservar texto no erro e limpar no sucesso. Nao bloquear implementacao independente por politica de retencao ainda pendente.
- Saída: C06/C07/C08; validacoes cliente/servidor coerentes; nenhuma listagem privada acessivel a aluno.

## T04 - Forms: prova e contrato
- 15/11: proposta de implementação A2 pronta em [T04_A2_PROPOSTA](T04_A2_PROPOSTA.md).
  Não implementada; autorização de regra e autorização de históricos permanecem
  separadas. Demonstração existente disponível por HTTPS 200, sem novo envio/sync.
- 14/11: consolidação atual e regressão concluídas: builds, 148/148 integração
  isolada, 26 E2E distintos (25/26 + 1/1 após rate limit), seis migrações e modelo
  EF coerentes. Novo smoke dev reutiliza contas/senhas e confere gate/calendário/
  perfis sem enviar conteúdo ou solicitar sync. Dev persistente restaurado,
  4 respostas/4 revisões/1 conclusão preservadas. Ver
  [evidência](evidencias/T04_RETOMADA_2026_11_14.md). Itens datados abaixo são histórico.
  Inicial real já validado em 07/11; não repetir envio/cadastro. Acompanhamento
  somente após 07/12/2026 01:27:46 Brasília. A2 definido por Arthur e reproduzido
  2/2 em Test (common/Day); corrigir/reparar histórico não autorizado nesta rodada.
  Novas importações Google dev bloqueadas por reauthorization_required.
- Incremento P03–P06 ACEITO manualmente por Arthur; isso NÃO é aceite T04 integral.
  Preparação do fluxo real de inicial/acompanhamento concluída localmente, sem
  placeholders/datas dev alteradas; reteste de relógio controlado10/10 em Test.
  Aguardar dois Form IDs/links/flags e zero envios antes do cadastro.
  07/11: K1 (A1/A3) VALIDADO_LOCAL e os dois instrumentos cadastrados no dev; próximo
  passo é o envio real único do inicial pela conta A (Acompanhamento 01 mantido
  com 3 obrigatórias por decisão de Arthur)
  ([evidência](evidencias/T04_K1_A1_INSTRUMENTOS.md)).
  [Roteiro](T04_INICIAL_ACOMPANHAMENTO_REAL.md),
  [evidência](evidencias/T04_INICIAL_ACOMPANHAMENTO_PREPARACAO.md).
- D27–D30 aprovadas por Arthur em 05/11 liberam gate, calendário e conclusão única;
  nenhuma conciliação retroativa nesta versão. Atraso/recorrência não aprovados,
  isolados em P23. Escopo local implementado/validado:142/142+rollback1/1,
  UI7/7 e16E2E distintos afetados. Dev migrado com hashes preservados, gate fechado
  sem initial configurado e admin mantido. [Plano/aceite](T04_P03_P06_EXECUCAO.md),
  [evidência](evidencias/T04_P03_P06.md); sem aceite integral/provaGoogle inicial,
  acompanhamento/Day ou T05.
- Consolidação 05/11: B conferida por Arthur, sem aceite T04. Dois novos testes
  reais de leitura passaram: Forms pageSize1 quatro páginas [1,1,1,0] e admin
  limit1 três páginas [1,1,1], mesmos três registros; dados/vínculos preservados.
  [Matriz atual/P03–P06](T04_CRITERIOS_CONSOLIDADOS.md),
  [Day preparado, não iniciado](T04_DAY_PROVA_REAL.md),
  [evidência](evidencias/T04_CONSOLIDACAO.md). Sem T05/Google alterado/conciliação.
- 05/11 20:05: nova resposta B após vínculo passou prova positiva Google real,
  exclusivamente B/v1/cinco obrigatórias, reprocessamento sem duplicação.
  Três respostas/três revisões; A e B antiga intactos, B antiga ainda unlinked.
  P06 não aprovada, Day não iniciado; T04 integral pendente.
  [Evidência](evidencias/T04_PROVA_B.md).
- 05/11 19:59: vínculo B confirmado pela ação humana e conferido no dev, exclusivo
  e auditado. A intacta; resposta B anterior preservada/unlinked/sem autor, sem
  duplicação (duas respostas/duas revisões). P06 sem aprovação/conciliação.
  [Evidência atual](evidencias/T04_PROVA_B.md); não repetir vínculo/envio ou iniciar Day.
- 05/11: resposta B real completa importada, mas unlinked/sem autor: vínculo B
  não efetivado neste dev, tentativa anterior expired. A histórica intacta e
  reprocessamento sem duplicar (duas respostas/duas revisões). Não é aprovação da
  associação B; P06 bloqueia conciliação retroativa. Day não iniciado.
  [Evidência atual](evidencias/T04_PROVA_B.md).
- Continuação após positiva: Test 22/22 nesta rodada (20 novos, duas regressões
  justificadas), incluindo recuperação/páginas/B/schema/v2/Day/HTTP/cancelamento
  e concorrência. Dev íntegro;
  patch de revisão antiga auditado e revisado. Sem novas provas Google externas.
  [Evidência](evidencias/T04_RESILIENCIA_VERSOES.md),
  [roteiro restante/P03–P06](T04_CENARIOS_RESTANTES.md); aceite integral pendente.
- Resultado atual 04/11: prova positiva A/deduplicação VALIDADO_INTEGRACAO no
  escopo delimitado. Uma resposta real/uma revisão associada a A, v1 completa;
  admin 200, anônimo 401, A/B 403; consultas repetidas sem novas linhas.
  Ajuste temporal testado 19/19 e revisado; vínculos e payload preservados.
  [Resultado e cenários](evidencias/T04_PROVA_POSITIVA.md). T04 integral pendente
  (B/negativos, paginação, falhas, versões, retomada/escala, Day e P03–P06), sem
  ACEITO. Abaixo permanece o histórico das etapas anteriores.
- Prova positiva em andamento em 04/11: endereço esperado A retificado pelo usuário,
  vínculo atual correspondente preservado. Baseline real vazio conferido; aguardando
  uma resposta humana antes de comprovar associação/consulta autorizada/reprocessamento.
  [Evidência específica](evidencias/T04_PROVA_POSITIVA.md). Sem repetir configurações,
  testes comprovados ou manutenção anterior; T04 não concluída.
- Correção pontual A executada em 04/11 após aprovação/testes/revisão: um vínculo
  errado removido com backup DPAPI recuperado antes; baseline real atual zero,
  preservação confirmada. Dev reiniciado; aguardando nova autorização humana A.
  Foco manutenção 21/21, regressão anterior ao teste extra 92/92. Sem concluir T04.
- Retomada 04/11: conta pretendida A confirmada por Arthur; procedimento pontual
  dev revisado por segurança e apresentado para aprovação antes da alteração.
  [Plano](T04_CORRECAO_VINCULO_DEV.md), ainda sem utilitário/teste/execução.
  Nova conferência Google/DB exigida na execução, sem tratar baseline antigo como atual.
- Investigação de A: usuário/API/proxy/SQL consistentes; endereço efetivo difere
  do informado por um `o` adicional. Sem troca automática de vínculo, sem nova
  autorização. Decisão humana sobre a conta pretendida pendente antes dos envios.
- Prova de vínculo A em 02/11: registro/auditoria concluídos, mas endereço Google
  diverge do esperado informado. Conferência humana pendente; envio A/B ainda
  não iniciado, sem alterar vínculo ou regra P06 por suposição.
- Etapa real em 02/11: proprietário autorizado, Form cadastrado e baseline vazio
  confirmado por varredura Forms API e DB/auditoria (última consulta 15:02:01 Brasília).
  Zero importadas/pendentes/erros. Validação de integração PARCIAL dessa etapa;
  vínculos/associação A/B, respostas reais/dedup/retomada/versões/Day ainda pendentes.
  Não é conclusão ou aceite T04.
- Correção de UI em 02/11: mensagem e botão de confirmação expirada corrigidos, TTL
  servidor mantido. Foco QA Google 4/4 (dois casos novos simulados) e build passaram;
  proprietária aguarda nova autorização/confirmar antes do prazo, sem aceite real.
- Retomada 02/11/2026: confirmação de invalidação recebida; implementação local
  VALIDADO_LOCAL, sem VALIDADO_INTEGRACAO/ACEITO. OAuth/correlação/vault/importador/
  worker/UI, duas migrações aditivas e testes: 72/72 .NET, 17/17 Chrome, builds e TLS
  passaram. Dev migrado preservando dados e contas, B fictício acrescentado sem reset.
  [Operação](T04_FORMS_EXECUCAO.md), [evidência](evidencias/T04_IMPLEMENTACAO.md).
  Aguardando autorização proprietária no navegador antes de baseline API e prova
  A/B. Flags manuais confirmadas; Google real/C13/C15/P03–P06 seguem pendentes.
- Estado em 01/11/2026: PREPARAÇÃO DOCUMENTAL, sem implementação ou prova real;
  T04 não concluída, sem VALIDADO_INTEGRACAO/ACEITO. Base main limpa em `56d4d92`
  (T03 integrada), branch `task/t04-forms-prova`, sem commit/push/merge.
- [Plano verificável e passos Google](T04_FORMS_PROVA.md),
  [evidência da preparação](evidencias/T04_PREPARACAO.md). Consulta Forms API
  recomendada para a prova local; nenhuma decisão P03–P06 resolvida por suposição.
- Próximo passo da preparação (histórico de 01/11): Arthur configura contas/projeto/Forms de teste; futura execução
  autorizada implementa prova mínima e executa cenários. Callbacks documentados
  ainda não existem. Sem T05/pontuação/3FM nesta execução.
- Dependências: T02; conta/configuracao Google para parte real.
- Trabalho: Definir e provar fluxo de identidade Google verificada, vinculo, atividade/versao e importacao de resposta. Comparar callback Apps Script e consulta API/reconciliacao; documentar cotas e onboarding de novo formulario, inclusive muitos Days. Fazer uma prova real com conta de teste. Validar dia de envio, nova versao e acesso anterior ao inicial. Se credencial faltar, concluir apenas contrato/fixtures e registrar prova real bloqueada.
- Saída: C09/C10/C11/C12/C13/C15/C25; demonstracao real distinguida de mock; gate P03 e fronteira P04 resolvidos para concluir respectivos fluxos.

## T05 - Ledger e progressao
- 04/12: implementados ledger de novas conclusões Forms, saldo/extrato e barra da Home.
  Migração/testes com PostgreSQL pendentes. Progressão comercial e ranking seguem
  critérios próprios. [Estado e cobertura](STATUS_DESENVOLVIMENTO.md).
- 15/11: primeiro corte independente delimitado no handoff: ledger interno para
  novas conclusões comuns elegíveis, transacional/idempotente e sem backfill dev.
  Aguardar A2 aprovado/resolvido/validado e autorização de início T05. Sem UI/II/
  ranking/Day neste corte, sem pontuar apenas pela autoria de respostas.
- Preparação de 14/11, sem implementação: [handoff técnico](T05_HANDOFF.md)
  identifica fatos imutáveis, transação, recuperação de conclusões já existentes,
  unicidade Day por aluno/data, saldo próprio, II e limite P15 do ranking.
- Dependências: T02; contrato T04; P03 para gate final.
- Trabalho: Implementar ledger e politicas aprovadas com chave unica/transacao. Integrar conclusoes Forms; nao pontuar genérico e especifico juntos. II com 200 sem nova compra/antigos requisitos. Home saldo/barra/explicacao; ranking restrito com criterio pendente separado. Testar 199/200, reenvio, versao, Day e concorrencia. Nao expor endpoint arbitrario para pontos em producao.
- Saída: C04/C11/C14/C16/C17/C26; concorrencia em PostgreSQL; integracao mock identificada se provedor real ainda bloqueado.

## T06 - Conteudos, lives e turmas
- Dependências: T02/T05; T04 para vinculos de atividades.
- Trabalho: CRUD incremental de modulos/aulas/materiais/avisos/lives, referencia de video e gravacao; preservar historico/exclusoes. Turmas alocadas pelo admin com capacidade concorrente. Clique live/WhatsApp aprovado idempotente, sem presencia comprovada. Nao implementar fila/autoinscricao. Integrar Forms cadastrados; upload real vem em T08/T09.
- Saída: C19/C20/C21 e testes de acesso ao nivel I/II; limites/realocacao dependentes de P13 claramente marcados.

## T07 - Compra, ativacao e reversao
- Dependências: T02/T05; gateway aprovado para parte real.
- Trabalho: Implementar compra inicial parcelavel e renovacao paga por dois anos, pedido/confirmacao/eventos idempotentes e ativacao por convite reemitivel. Conta existente, notificacoes fora de ordem e reversao da compra inicial sem direito independente cobertos. Liberação manual com mesmo direito/progressao. Nao usar assinatura recorrente nem checkout do II. Confirmar P09 antes de casos indefinidos. Adapter fake somente dev/test; integrar sandbox real quando configurado.
- Saída: C01/C02/C03/C04 e auditoria; reembolso preserva dados; garantia minima de seis meses; validade de dois anos, renovacao paga por dois anos, bloqueio e historico preservado. Cobrir C30/C32/C33 e resolver P19-P21 antes das fronteiras definitivas.

## T08 - Materiais e emails
- Dependências: T02/T06/T07; fornecedores aprovados para real.
- Trabalho: Integrar envio transacional de ativacao/recuperacao com retry e entrega sanitizada. Implementar avisos de vencimento por e-mail e na plataforma 60 dias antes e no vencimento, com agenda persistente, deduplicacao, recuperacao de falhas e C31; resolver P22. Materiais privados, upload com validacao de tipo/tamanho, acesso por nivel e links limitados. Videos integram no T09; nao armazenar binarios no banco. Confirmar P12 antes dos limites finais.
- Saída: C06/C22; tokens nao aparecem em logs/bundle; testes de falha, repeticao e arquivo de terceiro; adapter real provado quando configurado.

## T09 - Upload e progresso de video
- Dependências: T05/T06; fornecedor de video aprovado.
- Trabalho: Implementar upload admin pelo Reconexao ao fornecedor, status de processamento/erro e player autorizado. Calcular uniao de intervalos assistidos com validacao temporal razoavel, 40% para conclusao e 10 pontos. Confirmar politica P07; testar retomada/repeticao/salto/dispositivos e gravacao separada da live. Nao apresentar iframe generico como telemetria confiavel.
- Saída: C18/C19/C22; provider real e tokens verificados; mocks nunca aprovam streaming final.

## T10 - 3FM e editor parametrizado
- Dependências: T04/T05; especificacao oficial P08.
- Trabalho: Receber fonte oficial, mapear perguntas Google a dimensoes/pilares, parametrizar somente operacoes previstas e versionar configuração/publicacao. Implementar resultados no Reconexao com textos oficiais e testes de vetores. Nova configuracao nao altera resultado antigo. Sem expressao arbitraria/eval; sem inventar formula ou refazer questionario concluido. Se material faltar, limitar ao schema e estados bloqueados, sem resultado ficticio em producao.
- Saída: C12/C23/C24/C25 e retomada de preenchimento validada no Google; limites de editor aprovados.

## T11 - Paineis e acabamento
- Referência visual obrigatória reiterada por Arthur em 02/11/2026:
  [REFERENCIA_VISUAL](REFERENCIA_VISUAL.md). Interface provisória T01–T04 não tem
  aceite de fidelidade; usar o protótipo indicado também ao ajustar telas existentes.
  P18 parcialmente instruída por URL/fonte, ainda sem comparação renderizada.
- Dependências: T03/T05/T06; T10 para resultados reais.
- Trabalho: Consolidar dashboard aluno/admin e navegacao responsiva usando dados reais. Ranking somente admin, saldo proprio e atividade recente; nao fabricar faltas ou presença. Validar P15, teclado/labels/erros/loading e prototipo snapshot. Não redesenhar identidade nem criar telas fora do escopo.
- Saída: C26/C29; evidencias visuais quando ferramenta disponível; resultado 3FM indisponivel se formula ainda bloqueada.

## T12 - Seguranca e homologacao
- Dependências: Entregas funcionais anteriores e integracoes reais.
- Trabalho: Executar regressao e revisao independente, corrigir achados significativos e testar restauracao isolada, concorrencia e metas acordadas. Conferir Production sem fakes, segredos e dados ficticios. Revisar retencao P11 e clausula de encerramento P02 com responsaveis. Não publicar produção automaticamente.
- Saída: C01-C33 aplicaveis com PASSOU/FALHOU/BLOQUEADO/NÃO EXECUTADO; nenhum bloqueio essencial mascarado; aceite funcional do cliente.

## T13 - Publicacao e handover
- Dependências: T12 aprovada; autorizacao de publicacao.
- Trabalho: Preparar release e plano revisavel de deploy/migrations/rollback, publicar so mediante autorizacao especifica. Transferir controle de contas, codigo e documentacao, validar operacao em producao com smoke test sem dados indevidos. Registrar aceite e inicio das corretivas. Não contratar manutencao ou serviço pago por conta propria.
- Saída: C27/C28 e checklist de handover; status de cada limitacao e responsavel documentados.

## Entrega D32 — gerenciador nativo

Entrega única transversal autorizada por Arthur em 13/12/2026: motor/editor/preenchimento/versionamento de formulários, integração das categorias, 3FM e coexistência Google. Executar incrementos internos sem reabrir aprovações técnicas ordinárias. Base main `1fb907f`; branch `feat/native-forms-platform`. [Especificação e critérios](FORMULARIOS_NATIVOS.md), [evidência atual](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md). Baseline 206/206 real; validação final e aceite continuam separados.
