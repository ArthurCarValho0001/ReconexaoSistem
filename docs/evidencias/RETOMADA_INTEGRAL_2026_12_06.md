# Evidência da retomada integral de 06/12/2026

- Estado **IMPLEMENTADO** para o ajuste da fixture, o indicador administrativo
  e o ensaio de restauração. Builds aprovados. Validação integrada pendente.
- Base local `task/t04-forms-prova`, HEAD `b987241`, sem alterações no worktree
  OAuth. Inventário inicial de 26 arquivos rastreados modificados, 39 entradas
  não rastreadas, 1.465 inserções, 89 remoções e três novas migrações.
- Critérios C04, C05, C20, C26, C28 e C30. Sem migração nova nesta rodada.

## Causa do teste de acesso, catálogo e vigência

O teste fazia `POST /api/admin/learning/access/manual` com o mesmo UUID, aluno
fictício e motivo, após adiantar em seis meses o `TimeProvider` do host. O relógio
também é usado pelo ticket de autenticação, que vence em oito horas. A sessão
administrativa expirada provoca `401`, sem `Content-Type` e com corpo vazio.
O teste desserializava o corpo antes de conferir o status.

O grupo exige perfil `admin` e o filtro de CSRF valida `X-CSRF-TOKEN` nas escritas
autorizadas. A fixture solicita um token a cada POST. O desafio de autenticação
ocorre antes do filtro e do handler. O gate inicial é exclusivo do aluno e o
aluno da fixture conclui o inicial por importação fictícia em Test. O teste
agora distingue `403 access_required` do gate inicial e da sessão expirada.

Com sessão administrativa válida, o primeiro pedido e o replay da mesma
concessão devem responder `200 application/json`, com `id`, `startsAt` e
`endsAt` iguais. O teste renova as sessões nos saltos de relógio, confere o
status antes do JSON e mantém as verificações de exclusão de módulo rascunho,
módulo nível II e aula rascunho. No instante exato de `endsAt`, a nova sessão
do aluno recebe `403 access_required` para catálogo e o resumo indica `expired`.

## Execuções verificadas

| Teste ou comando | Resultado | Evidência sanitizada |
|---|---|---|
| PowerShell normal do Windows, antes da correção | INFORMADO POR ARTHUR | Docker 29.9.2, PostgreSQL Test saudável e migrações aplicadas. 171/172 em 137,3 s. Falha ao ler JSON na linha 135. |
| Prova de autenticação em TestServer, com relógio controlado | PASSOU | `POST /api/admin/learning/access/manual` no endpoint real mapeado respondeu `401`, sem `Content-Type`, corpo de zero bytes. Ticket emitido por rota de fixture do host em memória. Sem PostgreSQL. |
| `dotnet build Reconexao.slnx --no-restore -m:1 -p:UseSharedCompilation=false` | PASSOU | SDK 10.0.402. Zero erros e avisos. A primeira invocação padrão terminou com código 1, sem diagnóstico de compilação. |
| `npm.cmd --prefix src/frontend run build` | PASSOU | TypeScript e Vite concluídos. |
| Teste focal e suíte .NET após o ajuste | BLOQUEADO | O VSTest não conectou ao testhost local. Execuções abortadas antes dos resultados. |
| `LearningLogicTests` por chamada direta | PASSOU | 19 casos de regras de pagamento, vigência, progressão, vídeo e destinos de reunião, fora do VSTest e sem banco. |
| EF `migrations has-pending-model-changes --no-build` | PASSOU | Nenhuma divergência entre modelo e última migração. |
| EF `database update --no-build` para Test | BLOQUEADO | Npgsql retornou `SocketException (10013)` em `127.0.0.1:55433`. |
| Playwright `--list` | PASSOU | 32 cenários descobertos em seis arquivos. Execução E2E com API real bloqueada. |
| Scripts Node e simulação do ensaio de restauração | PASSOU | Sintaxe válida. Quatro cenários simulados cobriram sequência normal, divergência, falha de restore e recusa de volume persistente. |
| `verify-test-restore` com Docker e PostgreSQL reais | BLOQUEADO | Pipe `dockerDesktopLinuxEngine` inacessível a esta sessão. |
| Development e navegação de aluno/admin | NÃO EXECUTADO | A verificação de Test precede a migração aditiva. As conexões de loopback a 5001 e 5173 retornaram erro de permissão. |

## Pontos de revisão e versionamento

QA e segurança revisaram por leitura a fixture e o ensaio de restauração.
O dump foi movido para o tmpfs do contêiner Test e a execução exige uma origem
sem escritores ativos. A restauração verifica esquema importável e conteúdo
das tabelas. Continuam pendentes recuperação em outro cluster, papéis,
sequências e rollback.

O backup anterior à edição teve 65 arquivos verificados por SHA-256.
Um segundo checkpoint preservou a base Git em bundle verificado e 66
arquivos por SHA-256 em `local-data/backups/06-12-2026-retomada`.
O manifest desse checkpoint tem hash
`dd89774c04b17a6f7eaa5ac475d9954c99c985eb31fb0e681e5718c0eafe541f`.
Configurações ignoradas e bancos ficaram fora do backup do código.
Foi feita busca local por padrões de chaves, tokens, credenciais, e-mails e
URLs Google nos arquivos do inventário. A análise do diff deve preceder
publicação. A branch integral não apareceu localmente nem na busca remota.
A criação local falhou por permissão ao criar o lock em `.git/refs/heads`.
O repositório remoto estava público na consulta.

## Próxima validação em ambiente com acesso local

Use a ordem de execução em [EXECUCAO_LOCAL](../EXECUCAO_LOCAL.md). Confirme
PostgreSQL Test saudável, compile, aplique migrações em Test e limpe a fixture
E2E de Test antes do VSTest. Execute primeiro o teste focal, depois a suíte
completa. Faça o ensaio de restauração com os escritores de Test parados e
execute os E2E após preparar a fixture com a API Test. Development só deve ser
preparado após a prova de Test. Fornecedores, fórmula oficial do 3FM e regras
pendentes de renovação continuam tratados na
[matriz de critérios](../STATUS_DESENVOLVIMENTO.md).
