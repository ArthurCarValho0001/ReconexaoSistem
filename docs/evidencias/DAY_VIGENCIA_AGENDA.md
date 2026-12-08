# Evidência de Day, vigência e comunidade

06/12/2026. Branch local `task/t04-forms-prova`. Estado IMPLEMENTADO para
R13, cadastro do Day por data, verificação comercial dos exercícios comuns e
agenda de vencimentos. O aceite funcional integrado permanece pendente.

| Verificação | Resultado observado |
|---|---|
| Build da solução .NET com `--no-restore -m:1 -p:UseSharedCompilation=false` | Compilou. Dois avisos NU1900 pela indisponibilidade da fonte de auditoria NuGet. |
| Build de produção do frontend | TypeScript e Vite concluídos. |
| Chrome, `RECONEXAO_UI_DIST=1`, `learning.spec.ts` | 9/9 aprovados em 6,5 s com o bundle local e respostas de API simuladas. Cobrem cadastro Day, comunidade, último login, paginação de vencimentos, módulo, turma, aviso na Home, acesso e reunião. |
| EF Core, `migrations has-pending-model-changes` e `migrations script` | Modelo compatível com o snapshot. SQL incremental gerado incluindo a migração StudentLastLogin. |
| Casos de `LearningLogicTests` por chamada direta | 19 aprovados fora do VSTest, sem banco. |
| Migração em PostgreSQL Test | Bloqueada. SocketException 10013 no loopback. O Docker também recusou o pipe desktop-linux. |
| VSTest | Execução anulada após 90 segundos sem conexão com o testhost. |
| Git e demonstração | A criação da branch integral falhou ao gravar o lock em .git. Loopback bloqueado nas portas 5001 e 5173. |

## Comportamento implementado

- R29 registra no login bem-sucedido a última autenticação e retorna ao admin
  dois totais adicionais: logins com pelo menos 30 dias e data desconhecida.
  A migração preserva como nulo o histórico não observado. O teste integrado
  de fronteira foi compilado; execução bloqueada no Test.
- A Home do aluno mostra a data de vencimento e abre a área de renovação
  quando o servidor retorna aviso antecipado ou vencimento consumado.

- Day exige data de Brasília no painel. O cadastro usa o endpoint existente e
  mantém a conferência do Google Forms no servidor.
- Exercícios comuns exigem concessão vigente no instante do envio, inclusive
  em sincronização posterior ao vencimento. Sem vigência, a resposta recebe
  estado `access_required` e não gera conclusão ou crédito.
- A migração `AccessNoticeSchedule` cria duas datas por concessão e inclui
  concessões existentes. O aviso antecipado usa o início do dia local a 60 dias
  do vencimento. A chave composta evita repetição e a revogação retira a agenda.
  O painel administrativo considera o maior vencimento por aluno. O envio por
  e-mail, a confirmação de entrega e a idempotência do fornecedor estão pendentes.
- `CommunitySettings` armazena o convite configurado pelo admin.
  `CommunityClickAward` estende o ledger com chave fixa por aluno/comunidade.
  A rota de abertura valida perfil, gate, acesso comercial e CSRF. A troca do
  convite preserva o lançamento. A administração dos participantes é externa.

Os testes de persistência foram escritos para o banco Test descartável.
As migrações não foram promovidas ao banco dev. A prova Google real,
os fornecedores externos e a fórmula oficial do 3FM continuam pendentes.
