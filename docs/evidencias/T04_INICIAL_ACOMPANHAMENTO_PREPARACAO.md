# T04 — aceite do incremento e preparação dos instrumentos reais

- Estado: incremento P03–P06 **ACEITO por Arthur na conferência manual**; T04
  integral NÃO ACEITA/NÃO CONCLUÍDA. Próxima prova Google inicial/acompanhamento
  apenas preparada, ainda não executada.
- Autor: Codex principal; 05/11/2026 (Brasília). Branch task/t04-forms-prova,
  HEAD 56d4d92d6cebe2e53a42734e2f24f3acd3972e50; sem commit/push/merge.
- Critérios: C15, identidade/completude C10 e idempotência de conclusão C11 sem pontos.
- Alterações: documentação de aceite/roteiro e manifesto diagnóstico local ignorado.
  Nenhuma alteração de aplicação, schema, datas dev, contas, vínculos ou Google.
- Ambientes: Test descartável com TimeProvider fake/transportes fictícios; dev
  persistente apenas SELECT nesta preparação. Evidências de classes distintas.

## Execuções reais

| Comando/verificação | Resultado | Classe/limite |
|---|---|---|
| node scripts/local.mjs test --filter "FullyQualifiedName~FollowUpUsesCalendarBoundarySubmissionTimestampAndIndependentRegisteredActivities\|FullyQualifiedName~EntryCalendarTests" --logger "console;verbosity=normal" | PASSOU10/10 | Test Postgres55433: fluxo de fronteira1, calendário719/720/721h3, ambiguidades2 e guardas de URL4; não é Google real |
| node local-data/t04-pagination-preserve.mjs before | Dois vínculos/três importações/três revisões | Baseline dev, sem mutação |
| node local-data/t04-instruments-preflight.mjs | PASSOU | Owner autorizado, nenhum initial/seguimento proposto cadastrado, sem conflito dos ActivityIds; zero fatos de conclusão no dev |

Reteste focal justificado pelo pedido explícito de validar espera em Test com
relógio controlado; não foram repetidas suites completas/positivas Google.
O filtro de classe incluiu os quatro guardas de URL do fluxo de abertura. Fonte
da aplicação permaneceu inalterada. Nenhuma data/relógio dev/máquina avançada.

## Preparação e dependências

[Roteiro único](../T04_INICIAL_ACOMPANHAMENTO_REAL.md) define nomes, tipos e versões:
t04-inicial-real/initial/v1 e t04-acompanhamento-real-01/followup/v1. São novos
Forms separados, não o proof original. Ainda faltam IDs/links reais e conferência
manual das flags para validar snapshot/cadastrar. Nenhum placeholder foi inserido
no dev. Não é necessário novo grant/escopo/credencial/callback.

Após cadastro, inicial real poderá liberar gate e comprovar abertura antecipada
negada; positiva Google do acompanhamento depende do marco real de30dias calendário
Brasília. O relógio fake apenas comprova lógica local; não substitui essa prova.

Sem atraso/recorrência, pontuação, conciliação ou Day. B antiga continua pendente;
nenhuma associação retroativa autorizada. Sem senhas/segredos/respostas privadas
nesta documentação. URL/credenciais fictícias informadas somente na resposta final.

QA aprovou a revisão documental por leitura, sem executar testes ou acessar dados:
cadastro antes do envio, preservação da prova original e distinção entre relógio
fake/espera real estão explícitos. Preservação final por hash passou em todas as
categorias observadas (contas/vínculos/owner/Form/respostas/revisões).
