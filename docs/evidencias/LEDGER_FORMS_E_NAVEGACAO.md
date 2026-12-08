# Evidência de pontos de Forms e navegação

- Estado: IMPLEMENTADO para o ledger de novas conclusões e consulta do saldo próprio.
- Data e base: 04/12/2026, `task/t04-forms-prova`, HEAD `b987241`, alterações locais.
- Critérios trabalhados: C11, C13, C14, C17, C26 e C29. C16 fica pendente no servidor.
- Migração aditiva: `20261204160651_FormPointsLedger`, sem crédito retroativo.
- Ambiente: Windows, SDK .NET 10.0.402, EF 10.0.13, Node 24.22.2, Vite 7.3.7.

| Teste ou comando | Resultado real | Evidência sanitizada |
|---|---|---|
| `dotnet build Reconexao.slnx --no-restore -m:1` | PASSOU | API e projeto de testes, zero avisos e erros. |
| `npm.cmd --prefix src/frontend run build` | PASSOU | TypeScript, Vite e bundle com o símbolo Reconexão. |
| `dotnet ef migrations has-pending-model-changes --no-build --project src/backend/Reconexao.Api` | PASSOU | Sem alterações pendentes entre modelo e snapshot. |
| `dotnet ef migrations script 20261105234020_GoogleActivityCompletions --no-build --project src/backend/Reconexao.Api` | PASSOU | SQL gerado inclui apenas tabela/índices do ledger e registro da migração. |
| `node scripts/local.mjs test-db-up` | BLOQUEADO | Docker Engine sem pipe Linux; consulta ao WSL negada nesta sessão. |
| Integração de concorrência, transação, unicidade Day e papéis | NÃO EXECUTADO | Testes compilados. PostgreSQL Test indisponível. |
| `dotnet test tests/Reconexao.IntegrationTests --no-build --filter FullyQualifiedName~ThirtyLocalCalendarDaysPreserveHourAcrossHistoricalOffsets` | BLOQUEADO | VSTest abortou após 90 s sem conexão ao testhost, antes das asserções. |
| `npm.cmd --prefix src/frontend run test:e2e -- entry.spec.ts` | BLOQUEADO | Oito cenários interrompidos em `page.goto`, com `ERR_NETWORK_ACCESS_DENIED` para localhost. |
| Reteste com bundle compilado servido por interceptação Playwright | PASSOU | 9/9 no Chrome. HTML, JS, CSS e imagem reais do build; rotas de API simuladas. Inclui mobile a 360 px, saldo acima da meta, Day, gate, relatos, catálogo e indicadores admin. Configuração temporária removida após a prova. |
| `git diff --check` | PASSOU | Sem falhas de espaços, com avisos esperados de conversão LF/CRLF. |

## Achados e limites

- O saldo lê apenas a sessão do aluno e o ledger. O crédito integra a transação
  do importador, por conclusão recém-aceita, com 10 pontos e chave lógica única.
  Um Day usa a data de Brasília; comprovantes de autoria sem conclusão não são
  origem de crédito. A implementação depende dos critérios de elegibilidade da
  T04 e não altera a pendência de processamento fora de ordem A2.
- A navegação usa identidade visual, estrutura e componentes reaproveitados da
  T05 e do protótipo local. Apenas páginas com função real entram nos menus.
  O callback com `googleAttempt` abre a área Google do perfil autenticado.
  A fonte do corpo usa DM Sans se disponível, com fallback do sistema.
- O ranking remoto dependia de um contrato proposto e do desempate/recorte P15.
  A liberação do II no backend e a comparação renderizada com o Pages seguem
  pendentes. A barra registra a meta, além do saldo total.
- O painel administrativo agrega totais de cadastro, conclusão inicial e meta
  diretamente do banco. O contrato explicita que meta e direito comercial são
  contagens distintas. A prova de autorização e consulta com PostgreSQL segue
  pendente.
- Development não foi migrado, provisionado nem alterado. Não houve demonstração
  integrada nesta sessão. PostgreSQL e OAuth reais ainda precisam de prova.
- Revisão de código e QA realizados sequencialmente. Sem commit, merge,
  publicação ou alteração no worktree OAuth.
