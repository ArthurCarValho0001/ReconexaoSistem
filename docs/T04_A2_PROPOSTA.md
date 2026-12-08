# A2 — proposta de correção da ordem de sincronização

Data: 15/11/2026. Estado: PROPOSTA, aguardando autorização específica.
Base: `task/t04-forms-prova`, HEAD `b987241`; alterações locais anteriores preservadas.
Este documento não aprova a regra, não implementa código e não autoriza tratar históricos.

## Defeito e resultado proposto

Inicial enviado às 10h, Day às 10h03; importar Day antes do Inicial mantém a
resposta em `before_initial` mesmo após importar o Inicial. `Association` consulta
a conclusão já persistida; o atalho por hash igual só reavalia
`edited_policy_pending`. A reprodução common/Day está em
`A2Reproduction_LaterSubmissionImportedBeforeInitialRemainsPending`.

Proposta sujeita a aprovação: reavaliar exclusivamente candidatos `before_initial`
do mesmo aluno quando existir conclusão inicial válida, utilizando o `SubmittedAt`
original. Exigir envio >= envio inicial e todas as demais validações de cada tipo.
Não aceitar autoria como prova suficiente de conclusão. Não substituir conclusão
já aceita, escolher outra revisão ou reordenar retroativamente fatos existentes.

## Arquivos previstos após autorização

| Arquivo/área | Alteração prevista |
|---|---|
| `src/backend/Reconexao.Api/GoogleFormsImporter.cs` | Enfileirar novos candidatos e reavaliar candidatos do próprio Form dentro de Sync; compartilhar validações atuais de identidade/completude/tipo |
| Novo `GoogleInitialReassessment.cs` na mesma pasta | Seleção restrita, verificação da revisão original, transições e auditoria mínima |
| `GoogleModels.cs` | Modelo/índices da fila de candidatos; registro no ConfigureGoogle existente |
| Nova migração aditiva e `Migrations/FoundationDbContextModelSnapshot.cs` | Criar fila vazia com unicidade por resposta e FKs Restrict; nenhum backfill/UPDATE histórico |
| `GoogleActivityPolicy.cs` | Reutilizar RecordFirstCompletion; alteração só se necessária à composição transacional, preservando unicidade |
| `tests/Reconexao.IntegrationTests/EntryPolicyTests.cs` | Converter caracterização em expectativa aprovada e ampliar casos negativos, fronteiras, ordem e concorrência |
| `tests/Reconexao.IntegrationTests/GoogleIntegrationTests.cs` | Rollback, versões/revisões, filtro temporal e recuperação de candidatos |
| Documentos de contratos, modelo, decisões, estado, plano e evidência | Registrar somente a aprovação efetivamente recebida e resultados reais |

Sem alteração prevista de frontend, configuração Google ou worktree OAuth.
Não criar endpoint público de reprocessamento. Não implementar pontos nesta correção.

## Separação entre novos candidatos e registros históricos

Recomendação: fila persistente aditiva, inicialmente vazia, com referência única
à resposta e à revisão original observada como `before_initial`. Somente importação
nova após ativar a correção pode criar candidato automaticamente. Reimportar uma
linha antiga não a coloca na fila. Não usar apenas filtro de data configurável ou
varredura global de `before_initial`, que poderia atingir históricos no deployment.
Persistir apenas referências/metadados mínimos; não copiar respostas para a fila.

Acrescentar marco de ativação persistido no banco, único entre processos/reinícios,
inicialmente desativado. Ativação explícita após autorização, com instante UTC do
servidor registrado uma vez; não inferir corte de startup, relógio do cliente ou
variável alterável silenciosamente. Além de primeira observação, exigir createTime
e SubmittedAt >= corte. Assim, envios antigos ainda não importados também ficam
fora da correção prospectiva e dependem do procedimento histórico separado.
Essa delimitação conservadora integra a proposta a aprovar, não uma regra vigente.

São duas autorizações distintas:

1. Regra prospectiva e implementação/testes: criar/processar novos candidatos,
   preservando todas as exclusões abaixo. Migração sem candidatos históricos.
2. Históricos: operação futura separada, inicialmente só inventário/dry-run
   sanitizado, com lista explícita de IDs e revisão/hash esperados, contagens e
   critérios. Executar apenas após aprovação específica do lote/procedimento.
   Aprovar a regra prospectiva não autoriza esse lote nem sua execução no dev.

Nenhum inventário ou reparo histórico foi executado nesta preparação.
Uma falha, ambiguidade ou revisão divergente mantém o candidato sem conclusão;
não flexibilizar as validações para esvaziar a fila.

## Elegibilidade proposta

- Estado atual exatamente `before_initial`, mesmo aluno associado, Form/atividade
  e revisão original identificados. `before_link` e `unlinked` nunca entram.
- Vínculo verificado anterior ao envio e ao createTime; revalidar identidade com
  a política existente, sem trocar autor, normalizar aliases ou conciliar vínculo.
- Uma única revisão original, hash do payload decifrado igual ao persistido e ao
  da revisão; timestamps coerentes e preservados. Qualquer edição/revisão extra
  ou mudança de hash exclui promoção automática nesta proposta conservadora.
- Catálogo ativo e snapshot compatível/verificado; usar registro original da
  resposta, sem transferir para versão mais nova. Quarentena impede promoção.
- `SubmittedAt >= inicial.SubmittedAt`, mantendo precisão persistida pelo banco.
  Envios anteriores permanecem inelegíveis, mesmo importados posteriormente.
- Completude obrigatória conforme snapshot. Day usa dia de envio em Brasília e
  suas cinco obrigatórias; processar depois não muda a data. Followup exige também
  envio >= inicial +30 dias de calendário Brasília, preservando hora local e P24.
  Sem atraso, recorrência ou novas regras 3FM. Proof não gera conclusão.
- Se já houver conclusão da atividade, preservá-la com mesma revisão/data;
  a resposta extra não gera uma segunda conclusão ou substituição automática.

## Transação, concorrência e retomada

1. Preservar a transação de Sync, o `FOR UPDATE` do próprio Form e a ordem atual
   de aquisição do advisory lock do proprietário. Não adicionar locks de outros
   Forms dentro da transação do Inicial. Não presumir que locks por Form protejam
   sozinho atividades compartilhadas entre versões.
   Revisão estática encontrou possível inversão no caminho existente de falha:
   `failureTransaction` pode adquirir owner antes de atualizar o Form, enquanto
   outro Sync segura Form e espera owner. Prever reprodução concorrente e adotar
   Form `FOR UPDATE` → owner também nesse caminho, após autorização. Não foi
   reproduzido nesta preparação; não declarar deadlock validado ou corrigido.
2. Persistir resposta/revisão/candidato juntos. Após importar páginas, percorrer
   candidatos do **mesmo Form**, inclusive os que não vierem no filtro temporal
   atual do Google. A fila durável evita depender da sobreposição de dois minutos
   ou da releitura integral diária para redescobrir a resposta.
3. Revalidar todos os predicados e consultar a conclusão inicial confirmada.
   Antes da promoção, reler individualmente a resposta no Google pelo registro/ID
   original; comparar hash, identidade e instantes com a revisão persistida. A
   revisão única no banco não comprova ausência de edição ainda não observada.
   Erro/404/recusa mantém pendência; divergência suspende promoção automática e
   preserva a evidência original, sem substituir resposta/revisão nesse caminho.
   Sob isolamento atual, se ela ainda não estiver visível, manter candidato para
   a próxima sincronização. Não criar uma conclusão inicial provisória.
4. Promover estado, chamar RecordFirstCompletion e resolver candidato na mesma
   transação. Preservar IDs, hash, cifra, CreatedAt, SubmittedAt, ReceivedAt e revisão;
   apenas estado/metadados de processamento/auditoria podem mudar. AcceptedAt é o
   instante real de aceitação, nunca substitui o envio original.
5. Confirmar snapshot final antes do commit. Falha/cancelamento/quarentena reverte
   promoção, conclusão e resolução da fila junto com o ciclo; tentativa seguinte
   pode recuperar sem duplicar. Não marcar candidato consumido antes de confirmar.
6. Unicidade da fila por resposta e unicidades existentes `(UserId, ActivityId)`
   e `RevisionId` são a defesa final. Versões concorrentes mantêm a primeira
   conclusão validada/registrada; nenhuma escolha retroativa do menor timestamp.
   Processar candidatos em ordem determinística de importação/ID, sem alterar fatos.
7. Retentativas usam o agendamento existente; não prometer promoção imediata após
   o Inicial. Não há dependência de um evento em memória que possa se perder.
   Falta de grant ou indisponibilidade Google adia a revalidação de snapshot;
   não usar snapshot não conferido como atalho para liberar candidatos.
   Usar lotes limitados e ordenação estável; resolver explicitamente candidatos
   definitivamente inelegíveis, sem transformá-los em conclusão, para que não
   monopolizem o lote e impeçam o avanço de candidatos posteriores.

Auditoria registra somente tipo de ação/IDs técnicos estritamente necessários,
sem resposta, relato, e-mail Google ou segredo. Contadores de importação/revisão
continuam descrevendo payloads; documentar reavaliações separadamente para que
`unchanged` não seja interpretado como ausência de transição de elegibilidade.

## Dependências

Autorização explícita da regra acima e de sua fronteira prospectiva; aprovação
separada para qualquer lote histórico. Backend/testes PostgreSQL existentes bastam
para validar localmente com fixtures declaradas. Nenhum fornecedor novo necessário.
Google dev está `reauthorization_required`; reautorização humana é necessária para
nova prova externa, não para os testes isolados. Não alterar datas do dev nem
antecipar acompanhamento real de 07/12/2026 01:27:46 Brasília.

## Critérios de aceite da implementação futura

| Cenário | Resultado exigido |
|---|---|
| Inicial 10h; comum/Day 10h03; importação invertida | Após inicial confirmado e reavaliação, uma conclusão com revisão e envio originais; mesmo resultado elegível da ordem normal |
| Envio igual ao inicial | Elegível apenas se demais regras passarem; precisão de fronteira testada |
| Envio anterior ao inicial | Permanece sem conclusão e sem mudança de envio |
| before_link/unlinked, outro aluno, registro histórico fora da fila | Nenhuma reassociação, conclusão ou alteração |
| Edição/hash divergente/revisões extras/quarentena | Sem promoção automática; histórico e revisão original preservados |
| Edição externa não observada pelo incremental | Releitura individual detecta divergência; sem conclusão baseada somente na cópia local |
| Day fora do dia; followup antecipado/calendário excepcional | Sem conclusão; dia e fronteira pelo envio original, não processamento |
| Repetição e nova versão, extras e dois leitores concorrentes | Uma conclusão por aluno/atividade, sem substituir a existente |
| Inicial e atividade concorrentes, filtro não retorna candidato, reinício | Candidato durável recuperado após inicial visível, sem perda/duplicação |
| Falha após promoção antes do commit, snapshot muda ao final | Rollback integral; próxima tentativa recuperável |
| Migração e ativação | Fila inicialmente vazia; nenhum histórico promovido; dev preservado |
| Corte persistido e restart | Marco inalterado; envio anterior ao corte, mesmo importado pela primeira vez depois, não entra automaticamente |
| Falha de autorização concorrente com Sync | Mesma ordem Form → owner; ensaio controlado sem deadlock ou perda de candidato |
| Regressão | Builds, suítes locais afetadas e revisão QA/segurança; nenhuma alegação de Google real baseada em fixtures |

Autorizar estes critérios não significa aprovar pontos, reparo histórico ou aceite
integral T04. [Menor incremento T05 proposto](T05_HANDOFF.md).
