# Evidência T04 — prova real do questionário inicial

- Estado: inicial real VALIDADO_INTEGRACAO no dev (Google Forms real, conta A).
  Acompanhamento real pendente até o marco. T04 integral NÃO ACEITA.
- Data/autor: 07/11/2026 (Brasília), Claude Code; envio humano feito por Arthur.
- Branch/base: task/t04-forms-prova, HEAD 56d4d92, sem commit/push/merge.
- Critérios: C10 (identidade/completude), C11 (conclusão única sem pontos), C15,
  P03 (gate), P04 (marco de calendário), P05 (uma conclusão), P06 (B antiga intacta).
- Ambiente: Development/dev persistente (`reconexao_dev`), API `api-google` com o
  build que contém a correção A1. Sem migração, sem alteração Google, sem edição manual
  de banco; relógio do sistema e do dev não alterados.

## Classes de evidência

- **Google real:** uma resposta enviada por Arthur pelo botão da plataforma, conta A,
  cinco respostas fictícias; importada via Forms API com o grant existente.
- **Integração dev:** sincronizações pelo endpoint admin
  `POST /api/admin/google/forms/catalog/{id}/sync` (sessão admin + CSRF), consultas
  SELECT ao banco e chamadas HTTP de aluno/admin.
- **Testes locais:** os da rodada K1 (backend 146/146, E2E 26 casos), não repetidos.
- **Não executado:** acompanhamento real, Day (C13), versão incompatível (C12).

## Resultados reais

| Verificação | Antes | Depois | Resultado |
|---|---|---|---|
| Instrumento | `t04-inicial-real/initial/v1` ativo, 5/5 obrigatórias, sem erro | Igual, sem quarentena | OK |
| Sync automático (04:27:06 UTC) | 0 respostas | — | Envio ocorreu depois (04:27:46) |
| Sync manual 1 | — | `synced`, imported 1, revised 0, pending 0 | OK |
| Resposta (Id 4) | inexistente | `associated`, autor = aluno A, 1 revisão (Id 4), hash `BC0B4C7D06E7E39E…` | OK |
| Instantes | — | CreatedAt 04:27:46.576Z; SubmittedAt 04:27:46.576871Z; ReceivedAt 04:28:59Z | SubmittedAt vem do Google, não da importação |
| Ordem cadastro/vínculo/envio | — | vínculo anterior ao envio; cadastro anterior ao envio | OK |
| Completude | — | estado `associated` só ocorre com todas as obrigatórias preenchidas (5/5 no snapshot) | OK, sem ler conteúdo |
| Conclusão | 0 | 1: Id 1, initial, aluno A, RegistrationId do inicial, RevisionId 4, SubmittedAt = envio | OK |
| Auditoria | — | `activity_first_completion_recorded` = 1 | OK |
| Pontuação | — | nenhuma tabela de pontos/ledger existe | Não concedida |
| `/api/student/entry` (A) | `initial_required` | `completed`, initialCompleted true, inicial indisponível sem URL | OK |
| `/open` do inicial (A) | 200 com URL | 403 `activity_completed` | OK |
| Relatos (A) | 403 `initial_required` | POST com texto vazio → 400 de validação (gate liberado, nada gravado) | OK |
| Rota admin pelo aluno | 403 | 403 | OK |
| Admin | — | relatos 200, catálogo 200, rota de aluno 403 | Permissões preservadas |
| Acompanhamento | indisponível (`initial_required`) | indisponível (`followup_not_available`), sem URL; `/open` 403 `followup_not_available` | OK |
| Sync manual 2 | — | `synced`, imported 0, unchanged 1 | Idempotente |
| Contagens após sync 2 | respostas 3, revisões 3, conclusões 0 | respostas 4, revisões 4, conclusões 1 (mesmo Id/RevisionId/SubmittedAt) | Sem duplicação |
| Histórico (respostas/revisões Id ≤ 3, contas, vínculos, owner) | baseline | hashes iguais ao baseline | Preservado |
| Resposta antiga de B (Id 2) | `unlinked`, autor nulo | `unlinked`, autor nulo | P06 preservada |

## Marco do acompanhamento (P04)

- Envio válido: 2026-11-07 04:27:46.576871 UTC = **07/11/2026 01:27:46 (Brasília)**.
- Regra: mesmo horário local, 30 dias de calendário em America/Sao_Paulo.
- Liberação: **07/12/2026 01:27:46.576871 (Brasília)** = 2026-12-07 04:27:46.576871 UTC,
  igual ao `availableAt` devolvido pela API.
- O intervalo coincide com 720h porque não há mudança de fuso no período; a regra
  aplicada continua sendo a de calendário.

## Limitações

Acompanhamento real só pode ser enviado a partir do marco acima, pelo botão da
plataforma, conta A, com as três obrigatórias do v1 (decisão de Arthur). Day (C13),
versão incompatível (C12) e A2 continuam pendentes. Sem senhas, tokens, e-mails reais ou conteúdo
de respostas nesta evidência.
