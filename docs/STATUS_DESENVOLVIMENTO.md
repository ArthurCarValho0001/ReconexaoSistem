# Status de desenvolvimento — registro de continuidade

Atualizado: 20/11/2026 (sessão Claude). Ler junto com `ESTADO_PROJETO.md`, que mantém o histórico T00–T03.

## Situação atual

- Branch: `feat/t05-ledger-progressao`, criada de `main` em `56d4d92`.
- Inventário local do computador do Arthur (T04 Google Forms, worktree `ReconexaoSistem-Codex-OAuth`,
  alterações sem commit) **ainda não realizado**: o computador não estava conectado à sessão.
  Nada da T04 está no GitHub. Não fazer merge desta branch antes de comparar com a T04 local.
- Ambiente da sessão na nuvem: Node 22 e Chrome disponíveis; NuGet/.NET SDK e registries Docker bloqueados.
  Backend .NET só pode ser compilado/testado no computador do Arthur.

## Concluído nesta branch (frontend)

- Identidade visual do protótipo portada para o React: `prototype.css` (cópia do CSS aprovado sem o
  import do Google Fonts), DM Sans local via `@fontsource/dm-sans@5.3.0` (OFL), logotipo, ícones,
  tela de entrada `.welcome`, shell com sidebar/topbar, menus de aluno e admin.
- Home do aluno: painel "Seus pontos" (saldo, meta 200, barra acessível, últimas pontuações) e relato.
- Admin: Relatos dos alunos (lista paginada já existente, restilizada) e Ranking de engajamento.
- Textos/rótulos usados pelos E2E existentes foram preservados ("Sua conta", "Perfil: Aluno", "Entrar",
  "Seu relato", "Relatos recebidos", paginação, mensagens de sessão).
- Verificado: `tsc --noEmit` e `vite build` passaram; capturas desktop 1366px e mobile 390px em Chrome
  headless com API simulada (rotas interceptadas), sem erros de console.
- **Não verificado**: E2E Playwright com API real (exige backend .NET rodando no computador do Arthur).

## Decisões registradas

D27 (Day 12 perguntas/30 dias/bloqueio), D28 (3FM no primeiro acesso), D29 (CSS do protótipo prevalece),
D30 (II sem liberação definitiva só por 200 nesta etapa). Pendências novas P23 e P24.

## Próxima tarefa exata

1. Com o computador conectado: inventário local somente leitura (`git status`, `git worktree list`,
   branches, diffs, migrations da T04, busca de segredos), backup integral fora do repositório e
   proposta de commits por funcionalidade (T04 e OAuth separados).
2. Backend T05 (`Points.cs`): tabela de lançamentos com índice único (aluno, tipo, chave lógica),
   serviço interno idempotente, `GET /api/pontos/meus`, `GET /api/admin/ranking`, migration gerada no
   computador do Arthur depois de conhecer as migrations da T04.
3. Testes de integração: isolamento entre alunos, 401/403, idempotência, concorrência (lançamentos
   paralelos com a mesma chave), saldo 199/200, ausência de rota de concessão.
4. Rodar E2E completos e ajustar o que a mudança visual tiver quebrado.
