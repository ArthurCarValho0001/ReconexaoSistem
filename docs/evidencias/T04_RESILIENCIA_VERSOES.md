# T04 — resiliência, paginação, identidade e versões

- Estado: VALIDADO_LOCAL para cenários novos; prova positiva real anterior mantida.
  T04 integral não concluída/ACEITA.
- Data/autor: 04/11/2026, Codex principal; QA e segurança sem edição.
- Branch: task/t04-forms-prova; HEAD 56d4d92d6cebe2e53a42734e2f24f3acd3972e50,
  sem commit/push/merge. Alterações anteriores preservadas.
- Critérios: C10/C12/C25; suporte de importação C11; fronteiras backend C13.
- Alterações: ramo de revisão antiga divergente no importador, novos testes,
  [classificação/roteiro/decisões](../T04_CENARIOS_RESTANTES.md). Sem migração,
  T05, UI, contrato de pontos ou configuração Google nova.
- Ambiente: Windows, .NET 10.0.13; PostgreSQL Test descartável 127.0.0.1:55433,
  reconexao_test/usuário app test conferidos pela fixture. Transporte Google fake
  e HTTP handler fictício; chaves efêmeras separadas de dev.

## Execuções reais desta rodada

| Comando/cenário | Resultado | Evidência sanitizada |
|---|---|---|
| git status / branch / HEAD | Conferidos | Mesma branch/base, trabalho anterior mantido |
| node local-data/t04-preserve-check.mjs before | PASSOU | Dev: 3 usuários, 1 vínculo, 1 owner, 1 Form, 1 resposta, 1 revisão; hashes privados em local ignorado |
| dotnet build Reconexao.slnx --no-restore --disable-build-servers -m:1 | PASSOU | Zero avisos/erros; API dev pausada para liberar arquivos e depois reiniciada |
| node scripts/local.mjs test --filter FullyQualifiedName~GoogleIntegrationTests.Remaining --logger "console;verbosity=normal" | PASSOU 6/6 | Executado antes de acrescentar Day/token/refresh; seis cenários prioritários |
| Filtro adicional abaixo | PASSOU 14/14 | 12 novos casos e duas regressões pertinentes |
| node scripts/local.mjs test --filter "FullyQualifiedName~RemainingConcurrentImporters\|FullyQualifiedName~RemainingCancellationAfterFirstPage" --logger "console;verbosity=normal" | PASSOU 2/2 | Concorrência com contextos distintos e cancelamento real na página 2; transporte fictício |
| node scripts/local.mjs api-google | Reiniciado | Mesmo Development/dev; sem seed/reset/migração |
| node local-data/t04-preserve-check.mjs after | PASSOU | Mesmas contagens; hashes iguais para contas/senhas/perfis, vínculos, owner, Forms, respostas e revisões |
| git diff --check | PASSOU | Sem problemas de whitespace |
| Saúde final HTTPS /health/ready e UI | PASSOU 200/200 | CA validada; mesmos endereços locais |

Filtro adicional exato:

```powershell
node scripts/local.mjs test --filter "FullyQualifiedName~GoogleRecoveryTransportTests|FullyQualifiedName~RemainingDay|FullyQualifiedName~RemainingRepeatedPageToken|FullyQualifiedName~RemainingUnauthorizedGet|FullyQualifiedName~ContentChangeWithinSameMillisecond|FullyQualifiedName~LegacySingleRevisionPrecision" --logger "console;verbosity=normal"
```

Total: **20 casos novos + duas regressões pertinentes = 22/22**. Regressões de
conteúdo alterado/duas revisões e reavaliação de revisão única selecionadas porque
o ramo de revisões mudou. Suítes antigas sem relação e prova positiva Google não
foram repetidas.

## Achado corrigido e reteste

Segurança/médio: hash diferente com timestamp anterior era tratado como unchanged,
descartando observação e mantendo autor. Agora preserva payload/hash/timestamp
mais recente, guarda revisão antiga cifrada única e mantém edited_policy_pending
sem associação. Auditoria response_stale_revision_observed somente para revisão
nova. Repetição não duplica; watermark não recua. Não escolhe política P05 de
resposta vigente nem concede conclusão/pontos.

RemainingOlderChangedObservationPreservesLatestAndDeduplicatesRevision passou.
Também passaram: baseline/rollback/novo host, três páginas/filtros/token e
duplicata, B vinculado com identidade A digitada, schema alterado ao fim da leitura,
v2/Form distinto, HTTP/refresh limitado e fronteiras Day. Referências:
GoogleIntegrationTests métodos Remaining* e GoogleRecoveryTransportTests.

## Critérios e falta para cada um

| Critério | Resultado acumulado / falta |
|---|---|
| C09 | Evidência local anterior mantida; sem conclusão por retorno visual adicionada. Não repetido sem mudança |
| C10 | A real anterior; B vinculado/divergente e não vinculado passaram localmente. Falta Google real B/conta divergente |
| C11 | Dedup A real anterior; falha/cancelamento/concorrência/páginas/revisões locais passaram. Falta queda abrupta de processo e recuperação real; pontos por atividade/versão pertencem a T05 |
| C12 | Quarentena/rollback na mudança durante scan e v2 preservando v1 locais passaram. Falta cópia Google real/mudança controlada; limitação de mudança transitória documentada |
| C13 | Quatro fronteiras Brasília/processamento posterior locais passaram, relógio inalterado. Falta janela real Google/link direto/aba antiga; bloqueia aceite integral |
| C15 | BLOQUEADO por P03/P04; nenhum gate/prazo inventado |
| C25 | Admin/anônimo/A/B já comprovados com A real; três páginas administrativas locais passaram. Falta múltiplas respostas Google reais |

## Revisões e limites

QA e segurança aprovaram revisão estática do patch/testes, sem acessar dev/Google/
segredos nem executar testes; resultados funcionais são do principal. Novo host
no mesmo processo reaproveita vault efêmero: não comprova reinício de processo ou
DPAPI. Fake registra filtro, não o executa como o Google. Erros HTTP são simulados;
nenhuma indisponibilidade real induzida, consentimento revogado ou Form alterado.

Ambos revalidaram os dois testes finais de cancelamento/concorrência e a
documentação 22/22. Segurança pediu flags/baseline explícitos na cópia Day e
contextos independentes A/B; incorporados e aprovados na revalidação.

Nenhuma resposta real fabricada/enviada. Preservação por SQL somente leitura;
hashes/JSONs/keys/backups privados fora de Git/logs/documentação. Worker normal
pode consultar após reinício, sem representar nova prova externa de falha.
Roteiro B/negativos/versões/Day, pendências e recomendações P03–P06 no
[plano restante](../T04_CENARIOS_RESTANTES.md).
