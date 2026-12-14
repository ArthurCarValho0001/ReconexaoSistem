# Evidência D33 — retirada da integração externa de formulários

- Estado: IMPLEMENTADO / VALIDADO_LOCAL, sem aceite ou produção.
- Data:14/12/2026 (America/Sao_Paulo).
- Autoridade: ordem de Arthur para remover tudo referente ao Google Forms por não ser necessário.
- Base: branch feat/native-forms-platform, HEAD inicial07d17e8045e2cf434748d55524a59b8baa9e7223, PR#13 aberto; origin/main1fb907f reconferida, worktree limpo inicialmente.
- Objetivo: plataforma exclusivamente nativa, sem menus/rotas/OAuth/cliente HTTP/importador/worker/comandos externos, preservando dados históricos e ledger.
- Arquivos: backend de integração/modelos/Entry/Points/catálogo/3FM; frontend shell/Home/catálogo/testes; scripts de execução; docs de autoridade/contratos/operação.
- Dependências: modelo relacional de histórico ainda usa nomes físicos anteriores. Não apagar tabelas, respostas, pontos, chaves ou consentimentos; não reintroduzir transporte externo para lê-los. Links Meet de reuniões não são formulários e permanecem.
- Aceite técnico: ausência de rotas/menus/chamadas/worker de formulários externos; fluxo nativo completo preservado; histórico idêntico; builds, regressões adequadas e demonstração Dev com senhas estáveis; PR atualizado.

| Verificação | Resultado real |
|---|---|
| Git/status/main remoto | PASSOU: worktree inicialmente limpo, base main inalterada |
| Scripts locais | Imports/comandos externos retirados; syntax check Node passou |
| Backend/frontend e testes finais | PASSOU, resultados detalhados abaixo |

## Decisão sobre histórico

D33 substitui a coexistência D32. Retirar integração não autoriza apagar evidências/respostas/conclusões/pontos existentes. Modelos/tabelas anteriores são arquivo e integridade referencial, não serviço ativo. Migrações antigas e evidências históricas ficam preservadas. Autorizações externas não serão revogadas e credenciais privadas locais não serão expostas ou apagadas implicitamente.

## Fechamento real

Commit funcional: d35c03b67e86fd396c178dc8747d10d9cb695f03. PR#13 atualizado na mesma branch; sem merge/produção.

| Comando/verificação | Resultado | Evidência/limite |
|---|---|---|
| Build solução + build explícito Reconexao.E2EFixtures | PASSOU,0 avisos/erros | Agente backend; projeto fixture não está na solução principal |
| EF has-pending-model-changes --no-build | Nenhuma mudança pendente | Nomes CLR neutros mantêm ToTable/FKs antigos; nenhuma migration/DDL nova |
| Suíte.NET/PostgreSQL final |175/175,1m14s | tests/Reconexao.IntegrationTests/TestResults/native-only-backend-final.trx |
| Instalação limpa e upgrade representativo |18 migrations em ambos, PASSOU | verify-native-migrations.mjs; histórico sintético anterior idêntico |
| Build frontend TypeScript/Vite | PASSOU | Agente frontend |
| Nativo controlado |30/30,360/1440px | Dist da branch, APIs fictícias explicitamente identificadas |
| Catálogo/operação controlados |54/54,360/768/1440px | Fluxos Day/versão/exercício adaptados para nativo |
| Home/gate controlados |10/10 | Frontend; abertura/disponibilidade/DTO inválido |
| verify-native-e2e.mjs |6/6,26,3s | API/PostgreSQL reais em base temporária própria, removida ao concluir |
| Capturas reais | Preservadas | local-data/native-e2e/artifacts-1797217324290 |
| Suíte Playwright geral adaptada |44/44,30,4s | API/Test reais e casos controlados existentes; menus externos ausentes, rota antiga404 |
| test-entry-prepare e cleanup | PASSOU | Fixture agora NativeFormVersion/Submission/ActivityCompletion, cifrada com Data Protection compatível |
| prepare-native-demo.mjs | PASSOU; backup158820 bytes, Dev18 migrations | local-data/backups/dev-before-native-1797217444643.dump; dados/contas/senhas/vínculos/autorizações preservados |
| seed-native-demo.mjs repetido | PASSOU | Rascunhos anteriores preservados; admin/aluno autenticados; sem publicação/conclusão/pontos novos |
| GET Dev health/ready + callbacks retirados |200 /404 /404 | localhost5011, TLS com CA local; nenhum OAuth iniciado |
| git diff --check e revisão de padrões de segredos | PASSOU | Sem configurações, dumps, chaves ou credenciais locais no commit |

A suíte anterior277 torna-se175 pela retirada de89 testes exclusivos de OAuth/transporte/reparo/importação,4 validações de URL de lançamento e10 testes de sync/revisões/beforelink/A2; acrescentado1 teste de resposta arquivada pendente enquanto inicial nativo conclui. Não é supressão de testes de domínio: acesso, calendário719/721h, gateA/B/admin, vigência, catálogo, turmas/concorrência, reuniões, pagamentos, pontos, simulação, resultados e replay/rollback permanecem.

Primeira rodada174/175: o novo teste histórico comparava timestamp em memória com precisão100ns contra valor persistido em microssegundos. Corrigido o baseline para ser relido do banco, mantendo a comparação dos dados persistidos. Rodada final175/175. Nenhum teste foi relaxado para aceitar perda de dados.

## Revisão independente

QA confirmou retirada operacional e coerência de contratos. Encontrou referência transitória ao importador/vault no projeto de fixtures fora da solução; backend corrigiu, compilou explicitamente e principal executou prepare/cleanup e44/44. QA revalidou o arquivo final e fechou achados. Segurança confirmou por leitura ausência de transporte/OAuth/worker/rotas, preservação de sessão/CSRF/criptografia nativa/constraints e histórico. Nenhum revisor editou arquivos ou executou banco; os resultados são atribuídos aos implementadores/principal.

## Limites e operação

Não restam adaptadores, flags de ativação, comandos, menus ou rotas para reativar o provedor retirado. Nomes físicos anteriores permanecem em mapeamentos/migrations e scripts de preservação, sem integração ativa. O conteúdo anterior cifrado fica sem leitor operacional; manter chaves/vault históricos privados para recuperação futura, sem apagá-los ou revogar autorizações implicitamente. Evidências antigas continuam históricas. Meet/Zoom de reuniões não fazem parte da retirada.

Demonstração Development em https://localhost:5183 com API5011 e Dev55432, contas fictícias estáveis preservadas. Sem exigir conta externa. Conteúdo oficial/matriz/vetores3FM e aceite continuam pendentes; a retirada não os inventa. Não integrar novamente os serviços do PR#12.
