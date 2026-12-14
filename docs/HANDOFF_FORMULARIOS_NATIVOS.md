# Transferência técnica — gerenciador nativo de formulários

Atualização D33 (14/12/2026): esta entrega agora é exclusivamente nativa. OAuth, vínculo dedicado, importador, worker, rotas e comandos externos foram retirados. Os parágrafos de coexistência/pausa abaixo descrevem D32 anterior e estão substituídos; veja [retirada D33](evidencias/RETIRADA_FORMS_D33.md). Não integrar novamente o adaptador externo do PR#12. Dados/migrações/evidências históricos permanecem preservados.

Entrega de 13/12/2026 para revisão independente do Claude Code. Estado IMPLEMENTADO / VALIDADO_LOCAL, sem aceite, merge ou produção.

## Referências Git

- Base main auditada e reconferida: `1fb907f76425b36870aa7d611eff5275e8d86aed`.
- Branch: `feat/native-forms-platform`.
- SHA funcional final: `d626e3525415854225b62c7149d5d3321d17434d`. Commits seguintes apenas consolidam documentação e referências de publicação; o SHA atual da branch consta no head do PR.
- PR publicado: https://github.com/ArthurCarValho0001/ReconexaoSistem/pull/13 (draft, base main; sem merge). Head na abertura: `ff73a895f871ed1207696cd654b94c2d466c233a`; este registro de URL é um commit documental posterior. O head final verificável está no PR.
- Worktree: `C:/Users/Arthur/.codex/worktrees/native-forms-platform/ReconexaoSistem`.
- Checkout principal com alterações locais e worktree Claude foram preservados. Não aplicar patches dos checkouts antigos nesta branch.
- Commits funcionais: `be03d5e` especificação/auditoria/scripts; `a1f102e` motor/editor/categorias/tests; `d626e35` pausa operacional Forms/demonstração.

## O que foi implementado

Motor reutilizável com categorias fixas initial/followup/day/threefm/common, seis tipos de questão, editor administrativo, ordenação, alternativas, campos obrigatórios, disponibilidade, vínculo a módulo/aula por seletor, pré-visualização e simulação. Rascunhos editáveis com revisão; publicação imutável; nova versão, duplicação, arquivo e exclusão somente de rascunho sem histórico. Inicial é atividade única e usa nova versão para duplicar seu conteúdo.

Aluno responde na plataforma, sem Google, com autosave privado no servidor, retomada da versão iniciada, progresso, etapas e confirmação definitiva. Home abre o inicial nativo; exercícios aparecem no módulo/aula. Respostas finais não são alteráveis ou consultáveis em bruto pelo aluno. Admin consulta respostas legíveis e exporta CSV neutralizado/auditado. Listas, respostas e resultados próprios paginam50.

3FM: quarenta questões obrigatórias, cinco dimensões parametrizadas e quatro pilares fixos, valores0–4, pesos positivos, inversão explícita, fórmula decimal protegida, faixas aprovadas, classificação por razão não arredondada, AwayFromZero, empates, devolutivas, resultado geral/pilar/dimensão, radar, barras e histórico próprio. O motor `ThreeFmEngine.cs` e vetores sintéticos são reaproveitados do PR#12/branch `feature/t10-3fm`, sem merge daquela branch. O resultado geral aplica a mesma normalização ao conjunto, conforme a missão; agregação e vínculos oficiais ainda precisam da matriz/vetores finais.

Integração usa a mesma `GoogleActivityDefinition`, `GoogleActivityCompletion` e `PointAwards`. Origem Google ou nativa é exclusiva por constraint/FK. Conclusão, resposta, resultado e +10 ficam na mesma transação, serializados pelo lock compartilhado72504003. Day usa chave dataBrasília; demais atividades usam identidade lógica, independente da versão/origem. Gate, calendário30 dias, vigência, níveis e200 pontos reutilizam políticas existentes. Não houve backfill ou recálculo de histórico.

## Migração e operação

Migração nova única: `20261213214608_NativeFormsPlatform` (18ª na main desta entrega). Cria NativeFormVersion, NativeSubmission e NativeFormAudit, amplia conclusão com FK nativa alternativa e checks, adiciona triggers de imutabilidade e bloqueia downgrade com respostas definitivas. Questões/alternativas/configuração usam snapshot JSON tipado; respostas/resultados são protegidos por Data Protection, com chaves Auth persistentes existentes. IDs individuais são validados contra a versão.

Instalação limpa e atualização representativa passaram no PostgreSQL Test em bancos temporários. Dev recebeu backup e migração aditiva: respostas/revisões/conclusões/pontos, hashes de senha/perfil, vínculos e identidade/status de autorização Google preservados. Backup privado: `local-data/backups/dev-before-native-1797199751535.dump`. Não versionar/copiar esse backup para o PR. Não usar Down em Dev; desativar módulo preservando dados se necessário.

Flags:

- `NativeForms:Enabled=true` padrão; false suspende rotas sem apagar dados.
- `NativeForms:AllowSyntheticPublication=true` somente Test; Dev/Production recusam publicação sintética mesmo com flag.
- `Google:Enabled` continua a integração Google geral; `Google:FormsEnabled=true` padrão. False pausa novos cadastros/start proprietário/sync e worker Forms, mantendo OIDC/histórico. Não revoga/exclui e não cancela operação já em andamento. Não foi aplicado no Dev real.

## Rotas e contratos

Novas17 rotas, com inventário explícito e autorização testada:

- Admin: GET/POST `/api/admin/native-forms`, GET `/{id}`, POST `/{id}/{save,publish,archive,duplicate,new-version,delete,simulate}`, GET `/{id}/{responses,export}`.
- Aluno: GET `/api/student/native-forms`, GET `/results`, GET `/{id}`, POST `/{id}/{draft,submit}`.
- `/api/student/entry` acrescenta `nativeInitial`; `/api/student/catalog` acrescenta `nativeExercises`.
- Corpo limitado512KiB, revisão concorrente, CSRF em POSTs, identidade da sessão. Sem endpoint que aceite pontos/resultados do aluno.

Detalhes JSON e limites em [CONTRATOS_API](CONTRATOS_API.md). Decisão de prevalência D32 e requisitos em [FORMULARIOS_NATIVOS](FORMULARIOS_NATIVOS.md); rastreabilidade em [matriz](FORMULARIOS_NATIVOS_RASTREABILIDADE.md).

## Validação real concluída

- Build .NET0 avisos/erros; build TS/Vite passou.
- Baseline206/206; incremento backend68/68; regressão final277/277 (2m23s), TRX `native-release-final.trx`.
- Reteste dos módulos afetados101/101 após paginação, TRX `native-reviewed-retest.trx`.
- Playwright anterior47/47 (API/PG reais e casos controlados já existentes),1,5min.
- Catálogo/operação controlado54/54 em360/768/1440; nativos controlados30/30 em360/1440.
- Nativo real6/6 em1440/390: Home/inicial sem Google, gate, editor, catálogo, autosave/recarga, todos os tipos, replay/+10, CSV,40 questões, relatório/radar/barras/histórico/roles. Banco próprio temporário limpo, removido no final. Capturas: `local-data/native-e2e/artifacts-1797200271812`.
- `verify-native-migrations.mjs`: clean18/upgrade18, histórico Google fictício completo preservado.
- npm audit0; NuGet online sem vulneráveis.
- QA e segurança revisaram por leitura independente, sem editar/suites. Seus achados foram corrigidos/revalidados; veja [evidência detalhada](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md).

As falhas intermediárias e correções estão na evidência, incluindo inventário antigo de rotas, sincronização de localizadores/logout do E2E e o índice concorrente do PR#12 no Test compartilhado. Não foram apagados índices/proteções para produzir sucesso.

## Reprodução local

SDK10.0.405 e Node24.22.2, Docker/PostgreSQL18. Configuração local ignorada e credenciais existentes; nunca divulgar valores reais. Instalações globais não foram feitas.

```powershell
dotnet restore Reconexao.slnx --locked-mode
dotnet tool restore
npm.cmd --prefix src/frontend ci
dotnet build Reconexao.slnx --no-restore -m:1
node scripts/verify-native-migrations.mjs
node scripts/local.mjs test-entry-cleanup
node scripts/local.mjs test
npm.cmd --prefix src/frontend run build
```

Não executar a fixture global E2E com a suíte.NET em paralelo. A suíte.NET valida Test127.0.0.1:55433/reconexao_test/reconexao_test_app. Dev55432 permanece separado.

Para E2E nativo, iniciar Vite5183 com `RECONEXAO_API_URL=https://localhost:5011`, mantendo5011 livre (parar somente a API desta branch). Executar `node scripts/verify-native-e2e.mjs`. O runner cria sua base própria no cluster Test, inicia API5011, prepara somente dados sintéticos e remove sua base/processo ao terminar. Usa o mesmo certificado local ignorado. Preserva capturas fora da pasta que Playwright limpa.

Para regressão anterior: `auth-seed-test` → `test-entry-prepare` → `api-test` com RECONEXAO_API_URL5011; `RECONEXAO_E2E_URL=https://localhost:5183 npm.cmd --prefix src/frontend run test:e2e`. Depois encerrar essa API e executar `test-entry-cleanup`. O limitador normal de login permanece; helper aguarda janela quando necessário.

## Demonstração persistente preparada

Frontend `https://localhost:5183`, API `https://localhost:5011`, Development/Dev persistente. Os processos antigos5001/5173 continuam intactos. Contas fictícias `admin@example.test` e `aluno.a@example.test`, senhas estáveis preservadas em configuração ignorada e informadas diretamente a Arthur na resposta final. Nenhuma senha neste documento.

Admin → Formulários: dois rascunhos DEMONSTRAÇÃO SINTÉTICA (seis tipos e3FM40 questões). Abrir, reordenar, pré-visualizar e simular. A simulação3FM com todas respostas4 retorna100%, sem resposta oficial/pontos. Publicação sintética é recusada. Aluno mantém gate/acesso verdadeiro e não recebe concessão comercial ou conclusão falsa. Roteiro completo de preparação/reutilização em EXECUCAO_LOCAL; `seed-native-demo.mjs` foi repetido com preservação.

## Homologação e critérios independentes

1. Revisar diff/migration/constraints/triggers e executar instalação limpa/upgrade com backup próprio.
2. Conferir editor/versões/paginação, perda de conexão, autosave/retomada em outro navegador, nova versão durante preenchimento e janela encerrada; validar mensagens/teclado/leitores de tela.
3. Repetir inicial sem Google, gate/admin, acompanhamento antes/exato calendário local, Day antes/durante/depois e duas origens/datas; verificar acesso vencido e catálogo I/II.
4. Confirmar resposta/conclusão/resultado/ledger atômicos, replay e concorrência, falha/rollback e preservação histórica. Verificar titularidadeA/B/admin/anônimo e limites de corpo/CSV.
5. Receber instrumento oficial40 questões/alternativas; configurar matriz/dimensões/pilares, pesos/direção/devolutivas e vetores revisados. Comparar resultados/empates/fronteiras. Não usar exemplos sintéticos como oficial. C23/C24 sem aceite até homologação.
6. Conferir histórico Google e obter autorização específica para pausa operacional definitiva; não revogar consentimento ou excluir Forms/tabelas.
7. Resolver integração com PR#12 antes de integrar ambas as branches. Ele traz migration20261213194040, índice3FM, tabelas/configuração/importador próprios. Não aplicar patches/checks/snapshot por sobreposição. A main permaneceu1fb907f na última consulta; sem conflito com a main desta branch.
8. Política de retenção/exclusão, produção e demais fornecedores continuam pendentes. Sem merge/deploy nesta missão.

## Arquivos alterados

A lista abaixo é gerada do diff real contra origin/main; inclui documentação e scripts, sem arquivos ignorados.
- `docs/ARQUITETURA.md`
- `docs/CONTRATOS_API.md`
- `docs/CRITERIOS_ACEITE.md`
- `docs/DECISOES.md`
- `docs/ESCOPO.md`
- `docs/ESTADO_PROJETO.md`
- `docs/EXECUCAO_LOCAL.md`
- `docs/FORMULARIOS_NATIVOS.md`
- `docs/FORMULARIOS_NATIVOS_RASTREABILIDADE.md`
- `docs/MODELO_DADOS.md`
- `docs/OPERACAO.md`
- `docs/PENDENCIAS.md`
- `docs/PLANO_ENTREGAS.md`
- `docs/REGRAS_NEGOCIO.md`
- `docs/REQUISITOS.md`
- `docs/STATUS_DESENVOLVIMENTO.md`
- `docs/T10_3FM_ESPECIFICACAO.md`
- `docs/evidencias/FORMULARIOS_NATIVOS_2026_12_13.md`
- `scripts/local.mjs`
- `scripts/prepare-native-demo.mjs`
- `scripts/seed-native-demo.mjs`
- `scripts/verify-native-e2e.mjs`
- `scripts/verify-native-migrations.mjs`
- `src/backend/Reconexao.Api/EntryPolicy.cs`
- `src/backend/Reconexao.Api/FoundationDbContext.cs`
- `src/backend/Reconexao.Api/GoogleFormsImporter.cs`
- `src/backend/Reconexao.Api/GoogleIntegration.cs`
- `src/backend/Reconexao.Api/GoogleModels.cs`
- `src/backend/Reconexao.Api/LearningCatalog.cs`
- `src/backend/Reconexao.Api/Migrations/20261213214608_NativeFormsPlatform.Designer.cs`
- `src/backend/Reconexao.Api/Migrations/20261213214608_NativeFormsPlatform.cs`
- `src/backend/Reconexao.Api/Migrations/FoundationDbContextModelSnapshot.cs`
- `src/backend/Reconexao.Api/NativeForms.cs`
- `src/backend/Reconexao.Api/NativeFormsModel.cs`
- `src/backend/Reconexao.Api/NativeFormsValidation.cs`
- `src/backend/Reconexao.Api/Points.cs`
- `src/backend/Reconexao.Api/Program.cs`
- `src/backend/Reconexao.Api/ThreeFmEngine.cs`
- `src/frontend/e2e/auth.spec.ts`
- `src/frontend/e2e/native-forms.spec.ts`
- `src/frontend/e2e/native-real.spec.ts`
- `src/frontend/e2e/reports.spec.ts`
- `src/frontend/playwright.config.ts`
- `src/frontend/playwright.native-real.config.ts`
- `src/frontend/playwright.native.config.ts`
- `src/frontend/src/AppShell.tsx`
- `src/frontend/src/LearningCatalogPanel.tsx`
- `src/frontend/src/NativeFormFields.tsx`
- `src/frontend/src/NativeFormsPanel.tsx`
- `src/frontend/src/NativeThreeFmResult.tsx`
- `src/frontend/src/StudentEntryPanel.tsx`
- `src/frontend/src/style.css`
- `src/frontend/vite.config.ts`
- `tests/Reconexao.IntegrationTests/ActivationRouteTests.cs`
- `tests/Reconexao.IntegrationTests/EntryTestFixtures.cs`
- `tests/Reconexao.IntegrationTests/GoogleIntegrationTests.cs`
- `tests/Reconexao.IntegrationTests/NativeFormsTests.cs`
- `tests/Reconexao.IntegrationTests/NativeFormsThreeFmEngineTests.cs`
- `tests/Reconexao.IntegrationTests/NativeFormsThreeFmFixtures.cs`
- `tests/Reconexao.IntegrationTests/NativeFormsValidationTests.cs`
- `docs/HANDOFF_FORMULARIOS_NATIVOS.md` (este documento de fechamento)

## Fechamento vigente D33 —14/12/2026

Integração retirada no commitd35c03b: sem OAuth/worker/importador/transporte/rotas/menus/scripts externos; ActivityModels/ActivityData substituem os nomes ativos anteriores e preservam tabelas/históricos. EF sem alteração pendente: não há migration nova. Backend175/175, navegador geral44/44, nativo real6/6 e controles30/54/10 passaram. Dev revalidado com backup e preservação de histórico/senhas; interface atual5183 exclusivamente nativa. Ver evidência RETIRADA_FORMS_D33 para comandos, capturas, redução justificada de testes e revisões independentes. As instruções anteriores de coexistência/pausa/sync deste documento são históricas e não devem ser executadas. Manter chaves históricas para recuperação de arquivos, sem reativar integração.
