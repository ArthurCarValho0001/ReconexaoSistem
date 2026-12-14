# Critérios de aceite por fluxo

Registrar PASSOU/FALHOU/BLOQUEADO/NÃO EXECUTADO, comando ou passos, data, commit e
ambiente. Este arquivo não afirma que testes já foram realizados na aplicação.

| ID | Cenário obrigatório | Entrega |
|---|---|---|
| C01 | Checkout pendente/retorno visual não ativa conta nem concede direito | T07 |
| C02 | Confirmação repetida não duplica compra/direito; convite reemitido preserva compra | T07 |
| C03 | Revogação da compra única suspende I/II sem apagar saldo/respostas | T07 |
| C04 | Passar seis meses não encerra acesso ativo automaticamente | T05/T07 |
| C05 | Sessão anterior perde acesso após novo login, inclusive concorrente; logout e redefinição válida da senha revogam; só solicitar recuperação não revoga | T02 |
| C06 | Aluno A/anônimo não consulta recursos privados de B; nenhum admin criado por request de aluno | T02/T03 |
| C07 | Relato vazio/acima de 1000 rejeitado; sucesso limpa, erro preserva; sem pontos | T03 |
| C08 | Aluno não lista os próprios relatos; admins veem autor/data/texto | T03 |
| C09 | Abrir a tela, simular, salvar rascunho ou manipular retorno não concede conclusão/pontos | D33/nativo |
| C10 | Resposta nativa pertence exclusivamente ao aluno da sessão; IDs/e-mail enviados não trocam autoria | D33/nativo |
| C11 | Replay, requisições simultâneas ou nova versão da mesma atividade não duplicam conclusões/pontos; histórico permanece | D33/nativo |
| C12 | Versão publicada imutável; resposta usa snapshot iniciado, e nova versão não interpreta respostas antigas com configuração nova | D33/nativo |
| C13 | Day exige cinco perguntas e data de Brasília no servidor; requisições diretas antes/depois da disponibilidade são negadas | D33/nativo |
| C14 | Dois instrumentos Day na mesma data não concedem duas pontuações | D33/nativo |
| C15 | Antes do inicial permitir só conta/inicial/ajuda/logout/regularização, mantendo admin; acompanhamento após30 dias de calendário America/Sao_Paulo desde envio válido, preservando horário local, sem720h ou recorrência presumida | D33/nativo |
| C16 | 199 pontos não libera II; 200 libera sem compra/Mediação/acompanhamento extras | T05 |
| C17 | Duas transações simultâneas do mesmo evento geram um só lançamento | T05 |
| C18 | Saltos/repetição não aumentam área assistida; 39,9% não conclui, 40% válido conclui uma vez | T09 |
| C19 | Clique live e gravação são eventos separados; clique não chamado de presença real | T06/T09 |
| C20 | Despublicar/excluir aula preserva pontos/histórico; módulo com histórico protegido | T06 |
| C21 | Admin aloca respeitando vagas, inclusive simultaneamente; aluno não se autoaloca | T06 |
| C22 | Upload exige admin e limites; processamento/erro sem expor credencial mestre | T08/T09 |
| C23 | Vetores oficiais do 3FM produzem exatamente faixas, arredondamentos, empates e textos oficiais | T10 |
| C24 | Nova configuração 3FM não altera resultado histórico; parâmetros inválidos não publicam | T10 |
| C25 | Respostas nativas só são consultadas pelos perfis permitidos; aluno não lê respostas de terceiros nem respostas definitivas brutas | D33/nativo |
| C26 | Home exibe só saldo próprio e explicação; ranking restrito ao admin | T05/T11 |
| C27 | Production rejeita fake/bypass; segredos e dados privados ausentes do bundle/logs/repositório | T12 |
| C28 | Restauração de backup testada em ambiente isolado; publicação/rollback documentados | T12/T13 |
| C29 | Fluxos responsivos, teclado, labels e mensagens de falha avaliados em navegadores acordados | T11/T12 |

| C30 | Primeiro acesso vence após dois anos da ativação, bloqueado também no backend; URL/token de conteúdo não ultrapassa vencimento; testar links já emitidos no vencimento/suspensão; preservar histórico e caminho de renovação | T07/T08/T09/T12 |
| C31 | Avisos 60 dias antes e no vencimento, por e-mail e plataforma; retry não duplica; reinício não perde tarefas | T08/T12 |
| C32 | Preço só admin autorizado altera; aluno vê valor antes de pagar; confirmação repetida não duplica renovação | T07/T12 |
| C33 | Renovação concede dois anos conforme regra P19 aprovada; testar antecipada/tardia, fuso e limites do calendário | T07/T12 |

Teste de limite numérico usa política definida de precisão/contagem; não depender apenas de
arredondamento do frontend. E2E deve cobrir pelo menos fluxo aluno e admin com backend real.
Fixtures de API controlada não substituem os fluxos locais reais com servidor e PostgreSQL. Pagamento real continua sujeito à integração do fornecedor aprovado.

## D32 — critérios adicionais de formulários nativos

Aplicam-se os seis [critérios consolidados](FORMULARIOS_NATIVOS.md) e a [matriz de rastreabilidade](FORMULARIOS_NATIVOS_RASTREABILIDADE.md). A mudança não dá aceite automático a C09–C15/C23/C24/C25/C29; provas nativas e legadas devem ser distinguidas. Instrumento, matriz e vetores oficiais continuam condição de homologação metodológica, sem impedir o motor sintético isolado. Aceite pertence a Arthur.

D33 substitui os critérios específicos do provedor anterior pelos critérios nativos acima, preservando suas finalidades de identidade, completude, calendário, privacidade e idempotência. A integração externa retirada deve responder404, inclusive quando antigas flags são enviadas ao ambiente. Dados/migrações históricos não são apagados.

## Registro de execução — homologação independente de 14/12/2026

Commit: main `c041c28` (PRs #13 e #14). Ambiente: Chrome real com API e PostgreSQL reais, em banco temporário isolado no cluster Test; regressão em `reconexao_test`. Development sem escrita. Os resultados abaixo são técnicos/locais e **não** são aceite formal, que pertence a Arthur. [Evidência](evidencias/HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14.md).

| ID | Resultado | Como foi verificado |
|---|---|---|
| C09 | PASSOU | Simulação e rascunho sem conclusão nem pontos; campos `points`/`result` injetados ignorados |
| C10 | PASSOU | `userId` injetado ignorado; rascunho de B invisível para A; identidade só da sessão |
| C11 | PASSOU | 12 envios simultâneos resultaram em 1 conclusão e +10; replay sem pontos; nova versão da atividade não pontua |
| C12 | PASSOU | Edição de publicado 409; triggers bloqueiam UPDATE/DELETE por SQL; versão iniciada mantida após nova publicação |
| C13 | PASSOU | Day com 4 perguntas recusado; Day só na data de Brasília; listado apenas no dia |
| C14 | PASSOU (automatizado) | `DayAndFollowupEnforceCalendarAtServerAndDailyUniqueKey` |
| C15 | PASSOU | Gate: catálogo, pontos e acompanhamento 403 antes do inicial; acompanhamento indisponível a 30 dias − 5 min e disponível a 31 dias |
| C16 | PASSOU | 200 pontos liberaram módulo e exercício do Reconexão II no navegador |
| C23 | NÃO EXECUTADO (oficial) | Só vetores sintéticos; cálculo conferido manualmente (95,12% / 81,82% / 77,78%). Aguarda P08 |
| C24 | PARCIAL | Publicação inválida recusada (teste automatizado `ThreeFmNativePublishesValidConfigurationAndStoresOwnImmutableResult`) e resultado histórico imutável com instrumento sintético; instrumento oficial pendente |
| C25 | PASSOU | Anônimo 401; aluno em rotas admin 403; aluno sem respostas brutas finais; histórico 3FM só próprio; CSV neutralizado |
| C29 | PARCIAL | Desktop 1440 e celular 390/412 sem rolagem horizontal nos fluxos de formulários; revisão visual P18 e acessibilidade completa pendentes |
