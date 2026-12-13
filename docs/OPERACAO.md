# Operação, ambientes e segredos

## Desenvolvimento

Dados fictícios, banco local real, configurações ignoradas pelo Git. Cadastrar usuários
de teste por processo controlado. Fake providers explícitos e exclusivos de dev/test.
Portas/bancos próprios por worktree. Nada de secrets em prompts, screenshots ou fixtures.

## Homologação

Dados fictícios ou saneados, chaves sandbox e domínio/endereço distinto. Provar login,
Google, pagamento, vídeos e restauração. Não enviar e-mail real para alunos em testes.
Não reaproveitar credenciais ou cópia não autorizada de produção.

## Produção

Fornecedores aprovados, HTTPS, origem/CORS/cookies corretos, migrations revisadas,
primeiro admin controlado, backups e alerta de erros. Contratar plano não implementa
autorização. Testar que fake providers e endpoints de teste falham fechados.

## Publicação

Build e testes em CI, lockfiles, versão/release e changelog. Rotina de migração separada
e registrada, backup quando necessário, smoke test e plano de rollback compatível com
schema. Nem toda migração de dados tem downgrade seguro: registrar estratégia.
Nunca autorizar produção ou merge apenas por instrução genérica de implementação local.

## Recuperação e monitoramento

Definir retenção, responsável, teste de restore isolado, tempo e perda de dados aceitáveis.
Logs sem respostas/relatos/tokens. Alertar falhas de importação, filas paradas, confirmações
de pagamento e consumo. Cotas gratuitas podem interromper automações; documentar reprocessamento.
Não prometer monitoramento humano contínuo depois da entrega sem acordo.

### Ensaio de restauração do PostgreSQL Test

Com Docker e PostgreSQL Test operacionais e as migrações aplicadas, mantenha a API
Test, os workers e as suítes parados durante o ensaio. Use apenas dados fictícios.

```powershell
node scripts/local.mjs verify-test-restore
```

O comando exige o contêiner saudável do Compose Test com armazenamento temporário.
Ele executa `pg_dump` com formato custom no tmpfs, restaura em um banco temporário
do mesmo cluster e compara quantidade e SHA-256 dos registros de cada tabela
pública, inclusive histórico de migrações. Dados, hashes por tabela e o dump não
são exibidos. A origem fica somente para leitura. O comando remove o banco e o
arquivo temporários ao terminar, inclusive em falha recuperável.

O ensaio cobre a restauração lógica de dados e esquema. Ainda é necessário
validar restauração em outro cluster, configurações globais, sequências,
acesso com os papéis da aplicação e rollback da publicação antes de aceitar C28.

## Validade e renovação

Verificar validade no servidor em todos os acessos protegidos; ao vencer, bloquear conteúdos e manter caminho de renovação. Checkout deve distinguir compra inicial/renovação e validar confirmação idempotente. Agendar avisos persistentes 60 dias antes e no vencimento por e-mail e plataforma, com retry, reconciliação e alertas. Não depender de visita do aluno para enviar. Guardar preço do pedido e períodos anteriores. P19–P22 bloqueiam os comportamentos ainda indefinidos.

## D32 — atualização de operação

Novos instrumentos nativos funcionam sem OAuth Google; manter chaves Auth/Data Protection persistentes para ler os dados protegidos. Não remover vault Google, tokens ou dados legados. Backup do Dev antes de migration; validar primeiro `node scripts/verify-native-migrations.mjs` no cluster Test descartável. Desabilitar módulo nativo deve interromper operação sem apagar histórico. Exportação CSV exige administrador e auditoria, sem conteúdo das respostas nos logs. Retenção e descarte de dados sensíveis aguardam decisão própria.

### Controle independente do Google Forms

`Google:FormsEnabled` padrão true, subordinado a `Google:Enabled`. False bloqueia novos cadastros/start proprietário/sync e suspende buscas do worker Forms; não revoga tokens, não apaga dados e não desabilita OIDC do aluno ou GETs históricos. Pausa por configuração/reinício; operação em andamento pode terminar. Desativação definitiva somente após homologação. O teste `FormsCanPauseWithoutRevokingGoogleIdentityOrHidingImportedHistory` cobre catálogo/status e OIDC/operações pausadas; respostas históricas preservadas por revisão do código.
