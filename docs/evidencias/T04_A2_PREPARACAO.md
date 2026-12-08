# Evidência T04 — preparação A2

- Estado: PROPOSTA PREPARADA, sem implementação ou mudança de regra/registros.
- Data/autor: 15/11/2026, Codex, America/Sao_Paulo.
- Branch/HEAD: `task/t04-forms-prova`, `b98724150a4dbfb6ae84a619bd02ef311cc865df`.
- Critérios: C10/C11/C12/C15/C25; D27–D30 preservadas. Novo comportamento depende
  de autorização específica; reparo histórico tem autorização separada.
- Alterações nesta rodada: proposta A2, handoff T05, estado, plano e esta evidência.
  Alterações anteriores de código/testes/scripts/documentos preservadas.
- Migrações aplicadas/criadas nesta rodada: nenhuma.

| Verificação / comando | Resultado real | Limite |
|---|---|---|
| Git status, branch, HEAD e diff numstat | PASSOU | Alterações locais anteriores presentes, sem troca de branch ou descarte |
| Leitura Importer/ActivityPolicy e documentos vigentes | PASSOU | Causa A2 ainda no código; nenhuma modificação backend |
| HTTPS com CA local, frontend 5173/ e API 5001/health/ready | PASSOU, ambos 200 | Mantida demonstração existente; não valida nova importação Google |
| Revisão de segurança da estratégia | REALIZADA por leitura | Fila/corte, releitura individual, ordem de locks e ausência de lost wakeup; nenhum acesso DB/Google pelo revisor |
| Build, integração, E2E e reprodução A2 | NÃO REPETIDOS | Sem alteração de código; resultados anteriores 148/148, 26 E2E distintos e 2/2 A2 continuam evidência da rodada de 14/11, não execução nova |
| Reprocessamento histórico, regra A2, pontos | NÃO EXECUTADOS | Aguardar autorização específica |

## Achados

Possível deadlock preexistente (médio, leitura estática): Sync normal bloqueia Form
antes de owner; failureTransaction pode adquirir owner antes de atualizar Form.
Planejar teste e alinhamento Form → owner na implementação autorizada. Não foi
reproduzido nem corrigido. Hash/revisão local não comprova ausência de edição Google
ainda não importada: proposta exige releitura individual antes da promoção.

## Limitações e próximo passo

[Proposta concreta](../T04_A2_PROPOSTA.md) lista arquivos, dependências,
transação/concorrência, corte prospectivo, exclusões e critérios de aceite.
[Handoff T05](../T05_HANDOFF.md) delimita ledger interno de novas conclusões comuns
elegíveis, sem crédito de históricos/autoria ou antecipar II/ranking.
Google dev permanece com bloqueio de reautorização registrado na rodada anterior;
nenhum OAuth/configuração/envio/sync foi executado aqui. Development e contas
preservados; sem login/seed/reset nesta rodada. Worktree OAuth/orquestrador intocados.
Sem commit, push, merge ou deploy.
