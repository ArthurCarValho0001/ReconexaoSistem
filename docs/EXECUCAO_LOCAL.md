# Execução local — plataforma nativa

D33: todos os formulários operam no Reconexão. Não há configuração, credencial, autorização de proprietário, vínculo externo ou sincronização de formulários a preparar. Documentos/evidências antigos são históricos e não instruções operacionais atuais.

## Ambiente

Windows/PowerShell, SDK .NET10.0.405 (global.json), Node24.22.2, npm e Docker Desktop existentes. PostgreSQL18 por Docker Compose, Dev127.0.0.1:55432/reconexao_dev persistente e Test127.0.0.1:55433/reconexao_test descartável/tmpfs. Credenciais, certificados e chaves ficam em local-data ignorado; não usar dados reais em Test. Sem instalações globais ou fornecedores pagos.

```powershell
dotnet restore Reconexao.slnx --locked-mode
dotnet tool restore
npm.cmd --prefix src/frontend ci
dotnet build Reconexao.slnx --no-restore -m:1
npm.cmd --prefix src/frontend run build
```

## Preparação e serviços

`node scripts/local.mjs setup` prepara configuração local apenas quando ausente; `auth-setup` preserva senhas fictícias. Em checkout novo, não gerar credenciais novas para um banco existente: reutilizar a configuração ignorada correspondente. Segredos nunca entram no Git.

```powershell
node scripts/local.mjs docker-info
node scripts/local.mjs db-start
node scripts/local.mjs test-db-up
node scripts/local.mjs verify-storage
node scripts/local.mjs cert-export
```

O certificado local é exportado explicitamente, sem mudar confiança/PATH ou desativar TLS. Preservar chaves Auth/Data Protection entre reinícios. A ausência de encryptor XML das chaves locais permanece limitação operacional; configuração de produção depende do ambiente aprovado.

## Testes e migrações

Parar a API desta branch antes de compilar para evitar bloqueio do executável. Não parar serviços de outro checkout. Nunca executar fixture global E2E em paralelo à suíte.NET.

```powershell
node scripts/local.mjs migrate-test
node scripts/local.mjs test-entry-cleanup
node scripts/local.mjs test
node scripts/verify-native-migrations.mjs
```

O ensaio cria somente bancos temporários com prefixo reconexao_native_ no cluster Test, instala do zero e atualiza uma base anterior com histórico sintético. Compara os registros legados sem os exibir, depois remove somente os bancos criados. Nomes físicos históricos são preservados por compatibilidade; não representam integração ativa.

Para Playwright anterior com API e PostgreSQL Test:

```powershell
node scripts/local.mjs auth-seed-test
node scripts/local.mjs test-entry-prepare
$env:RECONEXAO_API_URL = 'https://localhost:5011'
node scripts/local.mjs api-test
# Outro terminal, mesma variável de proxy:
$env:RECONEXAO_API_URL = 'https://localhost:5011'
npm.cmd --prefix src/frontend run dev -- --port 5183
# Outro terminal:
$env:RECONEXAO_E2E_URL = 'https://localhost:5183'
npm.cmd --prefix src/frontend run test:e2e
```

Depois encerrar somente a API Test desta branch e executar test-entry-cleanup. O limitador de login permanece ativo; o helper aguarda sua janela quando necessário. Fixtures usam dados fictícios e não acessam serviços externos.

Para testes controlados do dist desta branch:

```powershell
$env:RECONEXAO_UI_DIST = '1'
npm.cmd --prefix src/frontend run test:e2e -- --config playwright.learning.config.ts
npm.cmd --prefix src/frontend run test:e2e -- --config playwright.native.config.ts
```

Para E2E nativo real, manter Vite5183 com proxy5011 e deixar5011 livre; executar `node scripts/verify-native-e2e.mjs`. Ele cria sua própria base Test limpa, migra, prepara contas sintéticas e inicia API5011. Ao terminar, preserva capturas em local-data/native-e2e/artifacts-*, encerra somente sua árvore de processos e remove somente sua base temporária. Não altera Dev nem o Test compartilhado.

## Demonstração persistente Development

Após as provas Test, usar backup e migração aditiva documentados. Nenhuma recriação/limpeza Dev, reset de senha, conclusão falsa ou acesso comercial real.

```powershell
node scripts/prepare-native-demo.mjs
$env:RECONEXAO_API_URL = 'https://localhost:5011'
node scripts/local.mjs api
# Outro terminal com a API Development confirmada:
node scripts/seed-native-demo.mjs
```

Vite5183 usa o proxy5011 acima. Admin/aluno fictícios admin@example.test e aluno.a@example.test têm senhas estáveis na configuração ignorada e são informadas diretamente na resposta final. O seed só cria/reutiliza rascunhos sintéticos; não publica, não pontua e não redefine senhas. Não executar contra Production.

Admin → Formulários → DEMONSTRAÇÃO SINTÉTICA: editar, ordenar, pré-visualizar e simular. Publicação sintética é recusada em Dev/Production. Aluno mantém gate e acesso reais; responda instrumentos oficiais somente após configuração autorizada. Instrumento/matriz/vetores oficiais3FM continuam pendentes de homologação.

## Outros módulos

Relatos privados: até1000 escalares Unicode, sem pontos/histórico do aluno, consulta admin. Arquivos PDF/MP4 privados e player local são explicitamente locais; provedores reais aguardam aprovação. Caminhos Learning__PrivateMaterialsPath/Learning__PrivateVideosPath podem ser configurados; launcher separa Dev/Test.

Bootstrap inicial admin é CLI explícita auth-bootstrap-admin com arquivo local-data/bootstrap-admin.json ignorado; recusa promover conta existente. Recuperação local grava mensagens LOCAL_SIMULADO fora do Git, somente Dev/Test. Produção recusa adapters fictícios.

`verify-test-restore` executa pg_dump/pg_restore em banco temporário Test com comparação de tabelas/sequências. Não usar db-recreate, db-stop, test-db-discard ou verify-persistence para preparar demonstração: esses comandos têm efeitos próprios e não são necessários para aplicar migrations aditivas.

## Controles nativos

NativeForms:Enabled padrão true; false suspende rotas sem apagar dados. NativeForms:AllowSyntheticPublication permite publicação sintética somente no Test. Limites:100 questões,30 opções,512KiB por escrita, texto curto500/longo10000, listas50 por página, CSV máximo10000 respostas com recusa explícita de excesso. Envio final, resultado, conclusão e ledger são transacionais; identidade e pontos nunca vêm do navegador.
