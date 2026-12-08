# Evidência T04 — K1 (A1/A3) e cadastro dos instrumentos inicial/acompanhamento

- Estado: K1 IMPLEMENTADO e VALIDADO_LOCAL. Instrumentos cadastrados no dev; prova
  Google do inicial/acompanhamento NÃO executada (nenhuma resposta enviada).
  T04 integral NÃO ACEITA.
- Data/autor: 07/11/2026 (Brasília), Claude Code, com autorização explícita de Arthur
  para K1 e para verificar/cadastrar os dois instrumentos no dev.
- Branch/base: task/t04-forms-prova, HEAD 56d4d92 (sem commit/push/merge).
- Critérios: C11 (conclusão única, sem pontos), C15, P05 (D29); regressões T02/T03.
- Migrações: nenhuma nova.

## Alterações

- `src/backend/Reconexao.Api/GoogleFormsImporter.cs` (A1): a reavaliação
  `edited_policy_pending` → `associated` (resposta com hash igual e revisão única)
  agora registra a conclusão pela mesma `GoogleActivityPolicy.RecordFirstCompletion`,
  ancorada na revisão original, dentro da transação única do Sync. Idempotência
  mantida por `ON CONFLICT (UserId, ActivityId)` e índice único de `RevisionId`.
  Antes, a resposta ficava associada sem conclusão e o gate continuava fechado.
- `tests/Reconexao.IntegrationTests/GoogleIntegrationTests.cs`: três casos novos
  (inicial reavaliado gera uma conclusão com revisão/`SubmittedAt` originais e libera
  `/entry`, com sync repetido; reavaliação antes do vínculo não conclui; conclusão
  já existente da atividade é preservada) e asserção de zero conclusões no caso proof.
- `src/frontend/src/StudentEntryPanel.tsx` (A3): somente texto; não promete
  "demais funcionalidades". Gate e comportamento inalterados.
- `src/frontend/e2e/reports.spec.ts`: espera explícita pela troca de página antes de
  ler os itens (corrida do teste exposta nesta rodada; código T03 inalterado).

## Resultados reais

| Comando / passo | Resultado real | Limite |
|---|---|---|
| `dotnet build Reconexao.slnx --no-restore --disable-build-servers -m:1` | PASSOU, 0 avisos/0 erros | — |
| `node scripts/local.mjs test --filter "...Legacy...\|PrecisionCorrection\|SingleRevisionCorrection"` | PASSOU 8/8 | Test 55433, transporte Google fictício |
| Mesmo teste novo com a chamada de conclusão desativada temporariamente | FALHOU 1/1 (`Assert.Single`, coleção vazia) | Prova de que o teste reproduz A1; correção restaurada e conferida |
| `node scripts/local.mjs test` (suíte completa) | PASSOU 146/146, 1m19s | Inclui T02/T03/T04 |
| `npm.cmd --prefix src/frontend run build` | PASSOU | — |
| `test:e2e -- entry.spec.ts` | PASSOU 7/7 | Fixtures HTTP |
| E2E completo contra `api-test` (após `auth-seed-test` e `test-entry-prepare`) | 1ª rodada 24/26: 2 falhas em reports | Ver achados |
| reports "admin consulta" após correção da espera | PASSOU 2/2 seguidas | — |
| E2E completo final | 25/26; a falha restante foi 429 do limite de login; `--last-failed` 1/1 | 26 casos distintos passaram; proteção não desativada |
| `t04-pagination-preserve.mjs after` contra baseline anterior do Codex | Todas as categorias preservadas; B antiga unlinked | Dev antes de qualquer escrita |
| `t04-instruments-preflight.mjs` | PASSOU (só proof; 0 definições initial; 0 conclusões; owner autorizado; ActivityIds livres) | — |
| POST `/api/admin/google/forms/catalog` (admin, CSRF) | 201 `t04-inicial-real/initial/v1` e 201 `t04-acompanhamento-real-01/followup/v1` | Snapshot lido pela Forms API com grant existente; nada alterado no Google |
| Snapshots gravados | Inicial: 5 itens, 5 obrigatórios, texto, VERIFIED, sem quiz. **Acompanhamento: 5 itens, só 3 obrigatórios**, VERIFIED, sem quiz | Divergência do roteiro; ver achados |
| Preservação após cadastro | users/links/owner/responses/revisions preservados; linha proof idêntica ao baseline; `forms` muda só pelos dois registros novos | Baseline anterior guardado em `local-data` |
| `/api/student/entry` do aluno A no dev | 200 `initial_required`; inicial disponível com URL; acompanhamento indisponível sem URL (`initial_required`) | — |
| `/open` do acompanhamento e POST relato pelo aluno A | 403 `initial_required` em ambos; relato não gravado | — |

## Achados

- A1 (alta) corrigido conforme acima; reteste focal e completo passaram.
- E2E reports (baixa, teste): leitura da lista logo após "Página 2"/"Página anterior"
  ocorria antes do efeito de recarga; asserção de paginação falhava de forma
  consistente. Corrigido só no teste com espera pela troca do item; 2/2 passaram.
- Instrumento Acompanhamento 01 (média, configuração): 2 das 5 perguntas não são
  obrigatórias. O servidor aceita, pois o tipo followup não exige cinco obrigatórias;
  completude passa a valer só para as 3 obrigatórias. Editar o Form agora mudaria o
  snapshot e o sync automático (~5 min) colocaria o registro em quarentena, e o mesmo
  Form ID não pode ser recadastrado. Decisão de Arthur em 07/11/2026: manter como
  está nesta prova (completude exigida das 3 obrigatórias); não editar o Form.
- Observação: tipos initial/followup não validam o número de perguntas obrigatórias no
  cadastro; a conferência é manual nesta prova.

## Limitações

Nenhuma resposta real enviada; conclusão real do inicial, liberação do gate e
acompanhamento após o marco de 30 dias de calendário continuam pendentes. A2 sem
mudança. Day não executado. Sem senhas, tokens, e-mails reais ou respostas privadas
nesta evidência. Revisões de leitura backend/frontend feitas por subagentes, sem edição.
