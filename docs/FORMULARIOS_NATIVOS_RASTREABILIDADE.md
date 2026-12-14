# Matriz de rastreabilidade — formulários nativos (D32/D33)

Data: 13/12/2026. A matriz relaciona a missão, código e testes reais. Os resultados finais e limites estão na [evidência](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md). IMPLEMENTADO não significa ACEITO.

| Requisito da missão | Código principal | Verificação / limite |
|---|---|---|
| Auditoria main, isolamento, preservação concorrente | Worktree `feat/native-forms-platform`, especificação D32 | Base `1fb907f`, PR #12 identificado, checkout principal/Claude preservados |
| Categorias fixas e tipos permitidos | NativeFormsValidation.cs | NativeForms validation + vetores 3FM; Test sintético |
| Criar/editar/reordenar perguntas e opções | NativeFormsPanel.tsx / NativeFormFields.tsx, NativeForms.cs | E2E controlado editor/reorder/validação e fluxo real |
| Rascunho/publicação/versão/arquivo/duplicação | NativeForms.cs Lifecycle, NativeFormsPlatform migration | PublishedImmutableNewVersionPinsDraftAndDoesNotReopenCompletedActivity; E2E editor |
| Imutabilidade e concorrência | Tokens Revision, lock PostgreSQL, triggers | Envio simultâneo/replay e imutabilidade API; FKs/constraints no Test |
| Pré-visualizar/simular sem efeitos | NativeForms simulate, renderer compartilhado | SimulationAndSafeCsvHaveNoExtraOfficialEffects + E2E controlado |
| Gate inicial nativo | NativeForms Eligibility, EntryPolicy HasInitial/NativeInitial | NativeInitialWithoutGooglePreservesGateDraftsIdorAndAtomicLedger; Home nativa controlada |
| Acompanhamento +30 dias locais | EntryPolicy.FollowUpAvailableAt reutilizada | Fronteira -1 tick/exata NativeFormsTests + regressão EntryPolicyTests/DST |
| Day cinco perguntas/data Brasília | NativeFormsValidation/Eligibility, ledger por data | DayAndFollowupEnforceCalendarAtServerAndDailyUniqueKey; fronteiras nativas e crédito diário único |
| Exercícios ligados ao catálogo, vigência/nível | LearningCatalog.nativeExercises, NativeForms Eligibility, inline no catálogo | NativeExerciseAppearsInPublishedCatalogAndHiddenModuleDeniesDirectSubmission; E2E real pelo módulo |
| Auto-save, retomada, progresso/etapas/confirmação | NativeStudentForm, NativeFormFields | E2E real seis tipos/recarga e 3FM de40 perguntas; controlado revisão de rascunho |
| Respostas finais privadas/imutáveis | NativeSubmission, ReadStudent/Responses | A/B/admin/CSRF + summary sem respostas, histórico próprio3FM |
| 3FM40/5/4, escala0–4, peso/inversão | ThreeFmEngine reutilizado do PR #12, NativeFormsValidation |47 vetores sintéticos do motor + validações e API; instrumento oficial pendente |
| Precisão/faixas/empates/devolutivas | ThreeFmEngine decimal, bandas protegidas | Vetores/fronteiras/arredondamento/empates; resultado geral sintético100 no E2E |
| Radar/barras/histórico próprio | NativeThreeFmResult.tsx, NativeResultHistory | E2E controlado e real desktop/mobile; texto acessível e meter |
| Resposta+resultado+conclusão+pontos atômicos | NativeForms Answer, ActivityCompletion, Points | LedgerFailureRollsBackAnswerCompletionAndPointsThenRetrySucceeds |
| Preservação/deduplicação do histórico | Atividade/conclusão/ledger compartilhados, arquivo preservado | Testes de histórico anterior e novo envio nativo sem crédito duplicado |
| Migrações incrementais e preservação | 20261213214608_NativeFormsPlatform, verify-native-migrations.mjs | Instalação limpa18; upgrade18 com Google resposta/revisão/conclusão/ledger fictícios idênticos |
| Autorização/CSRF/IDOR/CSV/limites | NativeForms, Program middleware, sessões existentes | NativeFormsTests + inventário explícito17 rotas + revisão segurança independente |
| Datas com offset/rascunhos invisíveis | Save UTC / ReadStudent bloqueia draft | ReviewCorrectionsProtectDraftMetadataNormalizeOffsetsAndReleaseUnusedInitialIdentity |
| Dependências e regressão | Lockfiles preservados | npm audit0; NuGet sem vulneráveis; baseline206, integral276 e retestes na evidência |
| Demonstração/homologação/transferência | EXECUCAO_LOCAL, HANDOFF_FORMULARIOS_NATIVOS | Demonstração Dev sem instrumentos sintéticos oficiais; homologação final pertence a Arthur |

Não há conteúdo oficial inventado, recálculo retroativo, reconciliação anterior ao vínculo, nova recorrência, Reconexão III, merge ou produção nesta entrega. Retenção de dados e metodologia final são pendências explícitas.

D33 retira o provedor e seus testes exclusivos. Resultados acima da entrega D32 permanecem históricos; a validação específica da retirada consta em [RETIRADA_FORMS_D33](evidencias/RETIRADA_FORMS_D33.md). Nenhum adaptador externo deve ser reintroduzido ao integrar o PR#12.

Homologação independente de 14/12/2026 (Claude Code): ver [evidência](evidencias/HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14.md), com defeitos H1–H6 corrigidos, regressão repetida e recomendação de encerrar o PR #12 como substituído.
