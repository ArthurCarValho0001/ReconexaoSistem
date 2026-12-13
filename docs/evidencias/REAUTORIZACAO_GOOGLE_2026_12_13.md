# Reautorização Google da proprietária em Dev — 13/12/2026

Pendência encerrada: a autorização da conta Google proprietária dos formulários, expirada em Dev desde 15/11/2026 (registrada em [homologação de 10/12](HOMOLOGACAO_CLAUDE_2026_12_10.md)), foi renovada por Arthur no navegador. Horários em UTC; Brasília é UTC−3.

## Ambiente

- Checkout `ReconexaoSistem-Claude`, conteúdo idêntico à `main` `bf17e0f` (merge do PR #9), sem alterações de código.
- API em Development com `node scripts/local.mjs api-google` (Google Forms real habilitado; `/api/admin/google/forms/status` sem sessão respondeu 401, não 503). Frontend Vite em https://localhost:5173.
- PostgreSQL Dev `reconexao-dev-db-1` (18.6, porta 55432), volume persistente preservado, 17 migrations (última `20261208220000_PointAwardOwner`). Nenhum reset, migration, seed ou recriação de conta.
- Todas as consultas desta evidência rodaram em transação `READ ONLY` como owner. Nenhum valor protegido (tokens, respostas cifradas, e-mails) foi exibido.

## Ação humana

Arthur entrou como admin local, usou "Autorizar conta proprietária", confirmou a conta e sincronizou os três formulários. O painel mostrou o estado Autorizada, e os avisos de recuperação pendente desapareceram.

## Autorização e auditoria

`GoogleOwnerAuthorization`: um registro, `Status = authorized`, `AuthorizedAt = 2026-12-13 16:47:46 UTC`, tokens protegidos presentes.

`GoogleAuditEvent` em 13/12:

| Evento | Qtde | Primeiro | Último |
|---|---|---|---|
| `form_sync_failed` | 9 | 16:34:51 | 16:45:00 |
| `oauth_started` | 3 | 16:40:36 | 16:48:09 |
| `oauth_candidate` | 1 | 16:46:12 | 16:46:12 |
| `owner_authorized` | 1 | 16:47:46 | 16:47:46 |
| `form_sync_completed` | 6 | 16:50:05 | 16:52:35 |

As falhas são as sincronizações automáticas anteriores à autorização. Depois de `owner_authorized` não houve nenhuma falha.

## Registros de sincronização

| Formulário | Tipo | Status | LastSyncAt (UTC) | LastCompleteScanAt (UTC) | LastError |
|---|---|---|---|---|---|
| t04-forms-prova v1 | proof | active | 16:52:24 | 16:50:05 | vazio |
| t04-inicial-real v1 | initial | active | 16:52:30 | 16:50:16 | vazio |
| t04-acompanhamento-real-01 v1 | followup | active | 16:52:35 | 16:52:35 | vazio |

Os horários de `LastSyncAt` correspondem a 13:52:24, 13:52:30 e 13:52:35 de Brasília, conforme o painel. No backup de 10/12 os três registros tinham `LastError = reauthorization_required`; agora o erro está limpo e o próximo ciclo está agendado (`NextSyncAt` 5 minutos depois).

## Preservação das respostas e ausência de duplicação

Comparação linha a linha, com todas as colunas (incluindo payload cifrado e hashes), entre o backup `local-data/backups/dev-antes-migracao-20261210-0002.dump` (lido com `pg_restore --data-only -f -`, sem restaurar) e o banco atual:

| Tabela | Backup 10/12 | Atual | Idênticas | Só no backup | Só no atual |
|---|---|---|---|---|---|
| `GoogleImportedResponse` | 4 | 4 | 4 | 0 | 0 |
| `GoogleResponseRevision` | 4 | 4 | 4 | 0 | 0 |
| `GoogleActivityCompletion` | 1 | 1 | 1 | 0 | 0 |
| `PointAwards` | 0 | 0 | 0 | 0 | 0 |

Distribuição atual das respostas: prova com 2 `associated` e 1 `unlinked` (as três respostas reais já registradas no C25), inicial com 1 `associated`, acompanhamento sem respostas. Última criação de resposta em 07/11/2026; nenhuma resposta, revisão ou conclusão nova nesta sincronização, porque não houve envio novo nos Forms.

Verificações de duplicidade, todas com zero linhas:

- `(RegistrationId, ResponseId)` repetido em `GoogleImportedResponse`;
- `(ResponseId, ContentHash)` repetido em `GoogleResponseRevision` (4 revisões, 4 distintas);
- `(UserId, ActivityId)` repetido em `GoogleActivityCompletion`;
- `EventKey` ou `CompletionId` repetido em `PointAwards`.

O ledger de pontos do Dev continua vazio, como antes da reautorização: a única conclusão é do questionário inicial, anterior ao ledger, e a sincronização não lançou pontos.

## Conclusão e próximos passos

Reautorização efetiva e sincronização real dos três formulários sem perda, alteração ou duplicação de respostas, revisões, conclusões ou pontos. A pendência "autorização da proprietária expirada em Dev" está encerrada.

Continuam pendentes as provas reais que dependem de novos envios nos Forms: C10 e C12 (nova prova associada), C13 (janela Day pelo link direto) e C15 (acompanhamento real). A autorização atual deve ser preservada para essas provas.
