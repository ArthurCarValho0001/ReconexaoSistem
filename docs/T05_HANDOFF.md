# Passagem técnica T04 → T05

Conferência de 14/11/2026, branch `task/t04-forms-prova`, base `b987241`.
T05 não implementada nesta rodada. T04 tem validação local e provas Google parciais;
não tem aceite integral. Fonte vigente: D05, D11, D18, D21 e D27–D30.

## Contrato existente que deve ser preservado

`GoogleActivityCompletion` é o fato aceito: `Id`, `UserId`, `ActivityId`, `Kind`,
`RegistrationId`, `RevisionId`, `SubmittedAt` e `AcceptedAt`. Índices únicos por
`(UserId, ActivityId)` e `RevisionId`, FKs Restrict e revisão original preservada.
`GoogleActivityDefinition` mantém tipo estável e uma atividade inicial lógica.
Migração vigente: `20261105234020_GoogleActivityCompletions` (sexta migração).

`GoogleFormsImporter.Sync` inicia a transação, bloqueia o formulário, importa todas
as páginas, registra revisão/conclusão e só confirma após conferir novamente o
snapshot. `GoogleActivityPolicy.RecordFirstCompletion` usa `ON CONFLICT DO NOTHING`.
O caminho de reavaliação de precisão temporal também chama essa política.
Não derivar lançamentos do campo mutável `GoogleImportedResponse.AssociatedUserId`:
revisões podem remover a associação sem invalidar/substituir uma conclusão aceita.

## Próximo incremento proposto

Atualização 15/11: [proposta A2](T04_A2_PROPOSTA.md) preparada, sem implementação
ou autorização de histórico. O menor incremento recomendado após A2 resolvido e
validado é **ledger interno transacional para conclusões elegíveis de formulários
comuns**, com 10 pontos fixos e chave única aluno/atividade. Usar exclusivamente
`GoogleActivityCompletion`, nunca autoria/estado associado como evento de pontos.

Esse primeiro corte inclui migração aditiva do ledger, FK de conclusão de origem,
serviço interno de lançamento dentro da transação que aceita a conclusão comum,
e soma interna verificável em Test. Não inclui ainda API/UI de saldo, barra, II,
ranking, Day, inicial/acompanhamento, 3FM, vídeos ou eventos de clique. São cortes
posteriores da mesma T05; não marcar T05 inteira pronta ao terminar esse núcleo.

Aceite mínimo: duas transações/versões da mesma atividade produzem um crédito de
10; resposta associada sem conclusão produz zero; before_link/unlinked/antes do
inicial e proof produzem zero; falha reverte conclusão e crédito juntos; repetição
não duplica. Simular esses fatos somente em Test, sem creditar o dev nesta etapa.
Nenhum saldo é informado pelo navegador e nenhum endpoint arbitrário é criado.

Para não atribuir pontos históricos implicitamente, o primeiro corte não executa
backfill: migração vazia e lançamento apenas no caminho transacional que aceita
novas conclusões comuns após ativação. A correção A2 e a concessão de pontos a
conclusões preexistentes são autorizações distintas. Planejar a reconciliação de
conclusões elegíveis preexistentes como próximo corte explícito, idempotente e
auditável; a conclusão inicial real dev fica preservada, sem crédito automático.
Não condicionar esse núcleo a P15/ranking, fornecedor comercial T07, fórmula 3FM
ou prova real futura de acompanhamento. Ele depende do contrato A2 aprovado,
da implementação validada e da autorização de início desse corte T05.

Os itens seguintes descrevem a expansão da T05, não o escopo mínimo acima.

1. Criar ledger aditivo com FK de origem e chave única por aluno/evento lógico,
   valor fixo de 10 calculado pelo servidor e instante de origem auditável.
   Não receber valor, aluno ou saldo do navegador. Não expor concessão arbitrária.
2. Integrar o lançamento Forms à mesma transação de importação/conclusão. Usar
   unicidade PostgreSQL, inclusive em duas atividades/versões sincronizadas por
   contextos distintos; um lock por Form sozinho não protege todas as origens.
3. Planejar recuperação idempotente de conclusões T04 preexistentes sem ledger.
   O dev já contém uma conclusão inicial real. Tratar esses fatos explicitamente
   na T05; não reinterpretar respostas antigas associadas, pendentes ou proof como
   novas conclusões, nem depender apenas de `inserted == 1` para recuperar lançamentos.
4. Forms comuns/inicial/acompanhamento pontuam uma vez por atividade lógica;
   proof nunca pontua. Uma submissão não produz evento genérico e específico juntos.
   Day exige chave por **aluno/data de Brasília**, obtida do registro original:
   duas atividades Day diferentes no mesmo dia não podem gerar dois créditos (C14).
5. Saldo deriva do ledger; API consulta usuário da sessão. Barra visual de 0 a 200,
   sem limitar o saldo total a 200. Política do II: saldo >= 200, com conta e direito
   de acesso válidos; sem compra específica, Mediação ou acompanhamento adicional.
   O direito comercial real é T07: não simular concessão no dev nem tratar sessão
   autenticada como compra/ativação. Isolar essa dependência na política e nos testes.
6. Ranking exclusivamente admin. Período e desempate continuam P15: preparar
   autorização/contrato sem escolher esses critérios por conta própria.

## Arquivos previstos e fronteiras

| Área | Arquivos/pontos de extensão |
|---|---|
| Origem Forms | `src/backend/Reconexao.Api/GoogleActivityPolicy.cs`, `GoogleFormsImporter.cs`, `GoogleModels.cs` |
| Ledger e saldo | Novo módulo de pontos na API; `FoundationDbContext.cs`, migração aditiva e snapshot |
| Autorização/progresso | `Program.cs`, `EntryPolicy.cs`, novo serviço/rotas próprias de progresso; preservar gate D27 |
| Home | `src/frontend/src/AuthPanel.tsx`, novo painel de progresso e estilos existentes |
| Testes | Novo conjunto de pontos em `tests/Reconexao.IntegrationTests`; regressão `EntryPolicyTests` e `GoogleIntegrationTests`; novo E2E de progresso |
| Contratos/documentos | `CONTRATOS_API.md`, `MODELO_DADOS.md`, `PLANO_ENTREGAS.md`, estado e evidência T05 |

Contratos ainda propostos, não endpoints disponíveis: consulta do próprio saldo,
progresso até 200 e elegibilidade do II; consulta administrativa paginada de ranking
após resolver P15. Não devolver saldos de terceiros na rota do aluno.

## Validação exigida na T05

- C11/C14/C16/C17/C26: reenvio, nova versão, duas atividades Day na mesma data,
  duas transações simultâneas, recuperação de conclusão sem lançamento e rollback
  conjunto de revisão/conclusão/ledger após falha no fim da varredura.
- 199/200 por fixture Test interna, sem endpoint de pontos e sem mudar dev; suspensão
  comercial preserva saldo e impede conteúdo conforme integração T07.
- Aluno consulta só saldo próprio; anônimo 401, aluno 403 no ranking, admin autorizado.
- Repetir os testes T04 de calendário, conclusão imutável, vínculo e extras;
  preservar contas, Forms e revisão inicial real durante migração dev documentada.

## Limites que não podem virar regras novas

C12 real (cópias/alteração controlada), C13 real (Day/link direto/virada) e
acompanhamento real após **07/12/2026 01:27:46 Brasília** continuam pendentes.
Não é necessário esperar essa data para desenvolver ledger isolado quando T05 for
autorizada, mas isso não encerra T04. A2 foi definido por Arthur e reproduzido
localmente em common/Day: envio posterior ao Inicial fica `before_initial` quando
importado primeiro. Correção e tratamento histórico exigem aprovação específica;
Arthur pediu somente diagnóstico/teste nesta rodada. 3FM segue sem fórmula oficial.
O grant Google dev está `reauthorization_required`; novas importações reais
dependem de ação humana, sem refazer OAuth automaticamente.

Importação fora de ordem tem limite explícito: resposta observada antes de importar
a conclusão inicial pode permanecer `before_initial`, mesmo com timestamp posterior
ao envio inicial. O teste `CommonAndDayDirectRepliesBeforeInitialStayPendingWithoutRetroactiveConclusion`
fixa ausência de reavaliação. O teste isolado
`A2Reproduction_LaterSubmissionImportedBeforeInitialRemainsPending` acrescenta
controle positivo e preservação da revisão/hash; seu sucesso caracteriza o defeito,
não aprova esse comportamento como regra. Não alterar incidentalmente na T05.
Não há conciliação pré-vínculo, edição, recorrência ou bloqueio por atraso aprovados.
OAuth pertence ao worktree separado, que não foi modificado nesta rodada.
