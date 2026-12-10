# Continuidade da auditoria de 09/12/2026

**Estado da entrega: validação integrada parcial.** Codex, horário de Brasília. Checkout isolado em task/auditoria-integral, HEAD 5347ded6fab64d4edf972845c9c2a134bc53b37f. O pai 6619caa é a materialização local da main remota 0ed3009c93994c93fc5fab9e531b7882daf082ce. A main local do checkout principal aponta para 56d4d92. Os worktrees principais continuam em b987241. O patch anterior tem SHA-256 F20604513F8D8242ED688FFF60E538938EFF637038FDB9C6B47D71E4AF40275A.

## Evidências integradas recuperadas

Os artefatos a seguir estão no local-data do checkout principal. O TRX e o registro de rotas vêm da execução anterior nesta mesma cópia, antes das alterações desta continuidade. A fase de instrumentação intermediária teve falhas de escrita no TSV e uma execução intermediária teve uma falha de gravação privada. A execução release encerrou com 205 aprovados, zero reprovados e zero ignorados, em 2,1934 minutos.

| Verificação | Resultado | Evidência |
|---|---|---|
| VSTest integral | 205/205. Inclui testes de domínio e testes com PostgreSQL. | auditoria-resultados/release.trx, SHA-256 643CC1758C838E15C277ED249BA9CC028D548968966A6FC442A2E264D52A6DD7 |
| Rotas da aplicação | 72 de 72 pares método/rota receberam requisição. 69 tiveram 2xx. Ambos os callbacks tiveram 302 e erros. GET do catálogo administrativo de Forms aparece somente com 403 para aluno. A rota auxiliar /media foi excluída. | audit-http-release.tsv, SHA-256 14A0B6115790F353AC4E84F3832CCE46E076664089EA7026BE4B0497A1C7D241. [Perfis e status por rota](MATRIZ_FUNCIONAL_72.md) |
| PostgreSQL Test e migration | A inicialização das fixtures exige reconexao_test em 55433 e chama MigrateAsync. A suíte passou com PointAwardOwner no modelo. O DDL também foi exercitado em tabelas temporárias com histórico válido e órfão, rejeição da exclusão do titular e comparação dos registros após rollback ao savepoint. A consulta independente da tabela de migrations, quantidade de órfãos e hash do ledger do banco inteiro precisa de registro de saída. | FoundationTests.PointAwardOwnerMigrationPreservesExistingRows, ambos os casos. O arquivo AuditPreflight.cs contém a consulta, sem resultado anexado. |
| Day C14 | Focal 10/10 e teste de dois formulários no mesmo dia aprovado também no TRX integral. | audit-day.log, EntryPolicyTests.DayIsListedInBrasiliaAndTwoFormsOnSameDateAwardOnlyOnce |
| Forms e concorrência | Duas sincronizações, falha na segunda página, rollback, cancelamento, recuperação após reinício e cursor futuro cobertos com banco real e transporte Google de teste. Houve uma conclusão/pontuação no cenário concorrente correspondente. | GoogleIntegrationTests no release.trx |
| Perfis, arquivos e vigência | Sessão, troca de perfil, CSRF, aluno A/B, anônimo, PDF privado e gravação com encerramento de janela passaram nos testes correspondentes. A gravação de 10.000 ms comprovou o limiar de 4.000 ms, replay e um crédito de dez pontos. | AuthTests, ReportTests, EntryPolicyTests, ActivationRouteTests. O Range isolado não comprova reprodução de um vídeo completo em navegador. |
| Pagamentos | Confirmação, reemissão, ativação, reversão e preservação da oferta original em replay passaram nas fixtures. Gateway externo e P19 permanecem pendentes. | PurchaseActivationTests e EntryPolicyTests |
| Playwright com serviços | Fundação 3/3, relatos 4/4, oito casos de auth.spec e o caso Google do aluno passaram nos logs. Alguns exercitam também falha de rede induzida ou recuperação. Na execução mista de contas passaram 11/21; nove falhas da fixture de entrada passaram no reteste 9/9. No Google, dois dos três casos aprovados usaram candidato simulado. A navegação administrativa geral e o caso administrativo Google ainda precisam de reteste integrado. | audit-browser-foundation.log, audit-reports.log, audit-browser-accounts.log, audit-google.log, audit-nav.log e audit-nav2.log |
| Restauração | O script existente compara hashes das tabelas sob snapshot exportado, sequências e o banco restaurado. Nesta sessão o Docker negou acesso ao pipe. Não foi localizada saída de sucesso deste ensaio. | scripts/verify-test-restore.mjs |

## Correções e comandos desta continuidade

- C32. O navegador arredondava o valor de renovação ao converter reais em centavos e também na exibição da oferta. O servidor aceita inteiros até 9007199254740991. O valor 90071992547409,90 produzia 9007199254740991 centavos em JavaScript. O teste de navegador falhou na exibição antes da correção. OperationsPanels.tsx passou a converter os dígitos diretamente e a formatar separadamente a parte fracionária. A regressão confere corpo do POST e valor relido. O campo fica bloqueado durante o salvamento.
- C29. A captura real do painel Google mostrou um travessão (U+2014), enquanto o seletor esperava hífen (U+002D). O teste agora exige o título acessível correto e o nível 3. No percurso geral, a cópia recuperada já esperava o 503 de Google desabilitado. A última tentativa registrada falhou em page.goto com ERR_CONNECTION_REFUSED antes do login.
- Cobertura HTTP. A asserção nova em GoogleIntegrationTests confirma que o administrador recebe o registro ativo pelo GET do catálogo após cadastrá-lo. Compilada. Reteste em PostgreSQL pendente.
- Backend: dotnet build Reconexao.slnx --no-restore -m:1 concluiu com zero erros e dois NU1900. Frontend: npm run build concluiu TypeScript e 49 módulos Vite. A versão disponível para este build foi 7.3.7.
- Com RECONEXAO_UI_DIST=1, npm run test:e2e -- --config playwright.learning.config.ts passou em 54/54 casos no Chrome, com 360, 768 e 1440 pixels. Foram usadas respostas controladas. O cenário de centavos também teve execução anterior vermelha. Resultados atuais em local-data/price-after.log dentro da cópia isolada.
- Verificação de dependências. O GHSA-p4f5-76q4-ffq7 inclui o Vite 7.3.7 quando o servidor de desenvolvimento é exposto à rede. O comando do projeto usa localhost. Manifesto e lockfile passaram a pedir 7.3.8, com integridade SHA-512 conferida em lockfiles publicados. npm ls vite --package-lock-only confirmou 7.3.8. A instalação não completou por ENOTFOUND para registry.npmjs.org. O próximo build e os testes com o pacote instalado ainda são necessários. [Aviso do mantenedor](https://github.com/vitejs/vite/security/advisories/GHSA-p4f5-76q4-ffq7)
- NuGet: 76 pares únicos de pacote e versão dos três lockfiles comparados com os intervalos oficiais via NuGet.Versioning. Nenhuma correspondência no cache cuja atualização é de 05/11/2026. A base online é posterior. O npm audit offline preservado informou zero; o log online registrou ECONNRESET. A auditoria atual de toda a árvore permanece incompleta.

## Continuidade e dependências

O Windows negou a conexão ao pipe dockerDesktopLinuxEngine. O teste TCP para 127.0.0.1 nas portas 5001, 5173, 55432 e 55433 retornou EACCES. A descoberta direta do teste de catálogo no VSTest 18.7.0 terminou sem conexão ao testhost após dez segundos. A demonstração persistente em https://localhost:5173 depende da API e do banco Development. O login atual das duas contas permanece sem confirmação.

Dos 33 critérios, C05–C08 conservam o aceite histórico. C14 está VALIDADO_INTEGRACAO. C04, C16, C17, C21 e C26 estão implementados com evidência por cenário. C23, C24 e C33 dependem de definições. Os outros 20 continuam parciais. A matriz individual registra as lacunas. [Estado por critério](../STATUS_DESENVOLVIMENTO.md)

### Verificações finais

O comando git apply --cached --reverse --check confirmou o patch original contra o índice isolado, sem aplicá-lo. O comando integral node scripts/local.mjs test --logger trx foi interrompido após permanecer sem saída e sem TRX nesta sessão. O comando focal direto diagnosticou a falha de comunicação com testhost. O total de 205 corresponde exclusivamente ao release.trx anterior. A configuração de senha fictícia do checkout principal difere daquela da cópia isolada. Nenhum login ou provisionamento em Development foi realizado nesta continuidade.

### Rechecagem do ledger

FoundationTests.AppliedPointAwardOwnerMigrationValidatesEveryLedgerRow passou a verificar a migration no histórico do EF, a FK validada com ON DELETE RESTRICT no catálogo do PostgreSQL e a ausência de órfãos no ledger inteiro. O build .NET passou com zero erros e dois NU1900. Nesta sessão, reconfirmamos EACCES nas portas 5001, 5173, 55432 e 55433 e a negativa no pipe do Docker. O novo teste aguarda execução no Test. A comparação pré e pós-migration do banco inteiro permanece sem saída registrada.
