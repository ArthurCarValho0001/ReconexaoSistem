# Evidência D33 — retirada da integração externa de formulários

- Estado: EM IMPLEMENTAÇÃO, sem aceite ou produção.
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
| Backend/frontend e testes finais | A EXECUTAR após implementação |

## Decisão sobre histórico

D33 substitui a coexistência D32. Retirar integração não autoriza apagar evidências/respostas/conclusões/pontos existentes. Modelos/tabelas anteriores são arquivo e integridade referencial, não serviço ativo. Migrações antigas e evidências históricas ficam preservadas. Autorizações externas não serão revogadas e credenciais privadas locais não serão expostas ou apagadas implicitamente.
