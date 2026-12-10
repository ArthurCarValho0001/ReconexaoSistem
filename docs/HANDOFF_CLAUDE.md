# Reconexão I e II — transferência para Claude Code

## Ponto de partida

A branch de integração é `integracao/claude-code`. A base remota verificada é `0ed3009c93994c93fc5fab9e531b7882daf082ce`, na `main` de `ArthurCarValho0001/ReconexaoSistem`. O checkout principal e o worktree OAuth estão em `b98724150a4dbfb6ae84a619bd02ef311cc865df`. A referência local antiga `origin/main` aponta para `56d4d92`. Confirme a referência remota antes de preparar qualquer merge.

A cópia de auditoria tem HEAD `5347ded6fab64d4edf972845c9c2a134bc53b37f` sobre a base materializada `6619caad4c83713b6059edfc4532b8776bf6712a`. Esta última tem a árvore `37476d60a38bb67a0f013926b08442cff4e93a55` e histórico sintético. Publique os deltas sobre a ancestralidade real da `main`. O bundle local preserva os commits originais. Confira o SHA da versão a usar com `git rev-parse HEAD` após obter `integracao/claude-code`.

| Cópia | Caminho |
|---|---|
| Checkout principal | `C:\Users\Arthur\Documents\GitHub\ReconexaoSistem` |
| Worktree OAuth | `C:\Users\Arthur\Documents\GitHub\ReconexaoSistem-Codex-OAuth` |
| Auditoria | `C:\Users\Arthur\Documents\GitHub\ReconexaoSistem\local-data\auditoria-main-0ed3009` |
| Integração e recuperação local | `C:\Users\Arthur\Documents\GitHub\ReconexaoSistem\local-data\handoff-claude` |

Os 106 caminhos alterados no checkout principal, 33 rastreados e 73 não rastreados, coincidem por hash Git com a base materializada da main, considerando a normalização de fim de linha. Os arquivos rastreados do worktree OAuth coincidem com seu HEAD. Os commits locais anteriores `62a0d31`, `a199e69`, `4cbab2e`, `6cf624d` e `b987241` estão preservados no bundle do checkout principal. Evite reaplicar esses commits e os checkpoints históricos sobre a main consolidada. A branch remota `feat/t05-ledger-progressao` tem histórico divergente e deve permanecer disponível como referência própria.

## Arquitetura e regras vigentes

O monólito ASP.NET Core/.NET 10 usa EF Core/Npgsql, PostgreSQL 18 via Docker Compose, identidade e sessão revogável, CSRF e armazenamento privado. React/TypeScript/Vite consome a API por proxy HTTPS. Backend e migrations ficam em `src/backend/Reconexao.Api`, frontend em `src/frontend`, testes em `tests`, ambiente em `infra` e `scripts`.

Leia [arquitetura](ARQUITETURA.md), [decisões](DECISOES.md), [requisitos](REQUISITOS.md), [regras](REGRAS_NEGOCIO.md) e [pendências](PENDENCIAS.md) antes de alterar comportamento. Vigência é de dois anos a partir da ativação, com garantia mínima de seis meses, avisos no vencimento e 60 dias antes. Reconexão II libera aos 200 pontos nas condições aprovadas. Inicial é obrigatório. Acompanhamento abre 30 dias de calendário em Brasília após o inicial válido, preservando o horário local. Day tem cinco perguntas e janela do dia em Brasília, sem bloqueio por ausência. Vínculo Google verificado precede submissão elegível. Vídeo pontua aos 40% de trechos válidos únicos. Turmas exigem alocação administrativa e controle de vagas. Fórmula oficial do 3FM, P19 da renovação, demais decisões em aberto e provedores externos exigem insumos ou aprovação.

A main já contém conta, vínculos e Forms, Day, catálogo, aulas, exercícios, agenda, comunidade, turmas, ledger, ranking, painel administrativo, cupom de ativação e operações de compra e renovação. Os documentos de evidência do catálogo, ativação, fila e agenda detalham as entregas incorporadas.

## Inicialização local

Use o PowerShell normal do Windows, Docker Desktop Linux Engine, Git, SDK .NET na versão de `global.json`, ferramenta EF restaurada por `dotnet tool restore`, Node conforme `src/frontend/package.json`, npm compatível e Chrome com Playwright. O roteiro completo está em [EXECUCAO_LOCAL.md](EXECUCAO_LOCAL.md).

1. Use a configuração local existente e confirme a origem do banco antes de rodar scripts. O comando `node scripts/local.mjs setup` só inicializa configurações locais ausentes. Preserve credenciais e volume Dev existentes, especialmente ao usar um checkout novo. Dev usa 55432 e volume persistente. Test usa 55433 e banco descartável. Não reutilize segredos de Test em Dev.
2. Rode `npm.cmd ci --prefix src/frontend --ignore-scripts --no-fund` e `dotnet restore Reconexao.slnx --locked-mode`. Build do backend com `dotnet build Reconexao.slnx --no-restore`. Build do frontend com `npm.cmd --prefix src/frontend run build`.
3. Use `node scripts/local.mjs test-db-up`, `migrate-test` e `auth-seed-test`, um comando por operação. Use `dotnet dev-certs https --check` e, com o certificado local confiável, `node scripts/local.mjs cert-export` se necessário. O export grava PEM e chave em local-data.
4. Inicie `node scripts/local.mjs api-test` e `npm.cmd --prefix src/frontend run dev` em terminais separados. Confirme `https://localhost:5001/health/ready` e `https://localhost:5173`. O teste Playwright usa contas fictícias. Leia as credenciais existentes diretamente do arquivo ignorado `local-data/auth-test.json` no computador, dentro do processo que realiza o login. Para demonstração Dev use `local-data/auth-dev.json`. As contas são `admin@example.test`, `aluno.a@example.test` e, em Test quando provisionada, `aluno.b@example.test`. Mantenha as senhas fora de logs, relatórios e Git.
5. Faça homologação com alterações de dados em Test. Somente depois da validação de Test, pare os processos Test e use o caminho documentado `db-start`, `migrate`, `auth-demo` e `api` com o banco Dev persistente. Para auditoria da rodada não acione e-mails externos nem pagamentos reais.

## Mudanças entregues sobre a main

Na tabela, TRX significa a execução histórica `release.trx` de 205 testes, antes do teste de ledger inteiro e das últimas asserções. E2E controlado corresponde a 54 casos com respostas de API controladas. As referências devem ser cruzadas com [matriz de critérios](STATUS_DESENVOLVIMENTO.md).

| Categoria e arquivos | Problema e solução | Evidência, dependência, risco e aceite |
|---|---|---|
| Backend — `GoogleFormsImporter.cs` | Em erro de importação, o estado poderia concorrer com nova sincronização. Usa bloqueio da inscrição e savepoint na mesma transação. Valida JSON e formato de páginas e exclui submissões futuras do cursor. | TRX cobre concorrência, rollback e recuperação. Retestar no banco e no Forms real. Observar espera pelo lock quando o fornecedor está lento. C09–C15, C17. |
| Backend — `GoogleIntegration.cs`, `GoogleTransport.cs` | Respostas podiam ser alocadas antes da checagem de tamanho. Limita o buffer do cliente Google a 8 MiB, usa descarte de requisição/resposta e normaliza o erro de limite. | Cobertura de tamanho declarado e sem declaração, interrupção, atraso e descarte. Validar com Forms real e páginas densas. C10–C13. |
| Ledger/migration — `Points.cs`, `20261208220000_PointAwardOwner.cs`, `FoundationDbContextModelSnapshot.cs` | Não havia FK de titular em PointAward. Adiciona FK obrigatória validada com `ON DELETE RESTRICT`. | DDL e dados temporários com/sem órfãos aprovados no TRX. Teste de todo o banco aguarda execução. Registros legados órfãos impedem a migration. C14, C16, C17 e C26. |
| Frontend — `OperationsPanels.tsx` | Arredondamento impreciso em centavos e aviso da concessão anterior ao trocar aluno. Conversão exata do campo, exibição em centavos e limpeza de aviso. | Erro reproduzido e E2E controlado aprovado em três larguras. Confirmar persistência e valor relido no PostgreSQL. C29, C32. |
| Toolchain — `package.json`, `package-lock.json` | Vite 7.3.7 incluído em GHSA-p4f5-76q4-ffq7. Lock em 7.3.8. | Lock conferido. DNS bloqueou instalação e build da versão nova. Os 54 E2E foram com 7.3.7. Auditar npm e NuGet online. C28, C29. |
| Operação — `scripts/verify-test-restore.mjs` | Fingerprint e dump podiam representar estados distintos. A origem passa a usar snapshot exportado de mesma transação. | Ensaio real pendente. Execute isolado e sem consumidores concorrentes de sequências. Compare esquema, dados e sequências restaurados. C28. |
| Integração — `ActivationRouteTests.cs`, `HttpAuditStartup.cs` | Faltava evidência de contrato por perfil e ambiente. Exercita rotas, os códigos esperados e coleta método, rota normalizada, perfil e status em TestServer. | 72 caminhos/métodos exercitados, 69 com 2xx. Instrumentação é opt-in no testhost. Se habilitada, a saída precisa ser local, gravável e fora do Git. Retestar callbacks e catálogo admin. C05–C08, C22, C25, C27, C30. |
| Integração — `CatalogExerciseTests.cs`, `EntryPolicyTests.cs`, `AdminOperationsFlowTests.cs` | Cobertura ampliada para histórico do exercício, Day único, vigência, operações administrativas e despublicação. | TRX e Day focal 10/10. Renovar a prova no navegador e verificar proteção de módulo com histórico. C04, C14, C16, C17, C20, C21, C26, C29–C31. |
| Integração — `FoundationTests.cs`, `LearningLogicTests.cs` | Valida comportamento da migration, modelo e integridade da FK aplicada. | Os dois cenários do DDL passaram. `AppliedPointAwardOwnerMigrationValidatesEveryLedgerRow` compilou e ainda precisa rodar. Comparar o ledger completo antes/depois em base representativa. C14, C17, C26, C28. |
| Integração — `GoogleIntegrationTests.cs`, `GoogleRecoveryTransportTests.cs` | Amplia cobertura de erro, concorrência, cursor futuro, limitação de HTTP e leitura do catálogo pelo admin. | A asserção mais recente de leitura admin compilou. Reteste PostgreSQL e Forms real pendente. C09–C15, C17, C25. |
| Integração — `RecordingFlowTests.cs` | Prova de gravação privada, upload, limiar de 40%, replay, dez pontos e encerramento da janela. | Cenário no TRX com TestServer e PostgreSQL. Reprodução de MP4 integral no player e verificação de requisições parciais no navegador pendentes. C17–C19, C22, C30. |
| Playwright — `auth.spec.ts`, `google.spec.ts`, `entry.spec.ts`, `learning.spec.ts`, `fixtureNavigation.ts`, `playwright.learning.config.ts` | Acrescenta navegação admin, corrige o seletor do título Google, isola navegação simulada e exercita UX, preço e concessão. | Fundação real 3/3, relatos reais 4/4, oito autenticações aprovadas, caso Google de aluno aprovado. Duas navegações admin aguardam reteste. Os 54 E2E controlados não substituem API real. C05–C08, C09–C15, C29, C32. |
| Documentação — `ESTADO_PROJETO.md`, `MODELO_DADOS.md`, `PLANO_ENTREGAS.md`, `STATUS_DESENVOLVIMENTO.md`, `evidencias/AUDITORIA_MAIN_2026_12_08.md`, `evidencias/CONTINUIDADE_2026_12_09.md`, `evidencias/MATRIZ_FUNCIONAL_72.md`, `HANDOFF_CLAUDE.md` | Registra integridade, diferença entre execução compilada e validada, cobertura HTTP e estado atual. | Use as linhas datadas mais recentes. Confira resultados novos antes de alterar o estado dos critérios. |

## Evidências e sequência de homologação

- Consulte o [relatório de continuidade](evidencias/CONTINUIDADE_2026_12_09.md) e a [matriz das 72 rotas](evidencias/MATRIZ_FUNCIONAL_72.md). O TRX, TSV e logs históricos estão em local-data do checkout principal. C05 a C08 conservam aceite histórico, C14 tem validação integrada, cinco critérios estão implementados, 20 parciais e três bloqueados. Não há novo aceite formal.
- Rode `node scripts/local.mjs test --filter FullyQualifiedName~AppliedPointAwardOwnerMigrationValidatesEveryLedgerRow`. Registre em Test o histórico EF, a FK validada, contagem de órfãos e prova de conteúdo do ledger em snapshot antes e depois da migration. Rode a regressão .NET completa após o build.
- Navegue com API e PostgreSQL reais como aluno e administrador. Dê prioridade ao catálogo de Forms administrativo e ao percurso geral pelos painéis, incluindo pesquisa de aluno após recarregar. Percorra menus, formulários, filtros, publicações, arquivamentos, mídia, Day, pontos e operações. Observe Console, Network, erros JS e persistência. Exercite as políticas de anônimo, aluno A/B e administrador com fixtures.
- Execute `node scripts/local.mjs verify-test-restore` com Test saudável e descartável. Valide Vite, npm e NuGet. Corrija os defeitos confirmados e conclua os requisitos aprovados que faltam. Atualize a main somente após as verificações obrigatórias e revisão dos critérios abertos.

## Recuperação e confidencialidade

Em `local-data/handoff-claude` ficam a cópia consolidada, patch sobre a main materializada e bundle local. Em `local-data/backups` ficam versões anteriores do checkout principal. Em `local-data/auditoria-main-0ed3009/local-data/backups/integral-1796867687608` ficam manifesto, bundle original, patch e cópias dos 25 arquivos. O checkpoint `06-12-2026-entrega` contém um checksum divergente no verificador e deve ser tratado como evidência histórica. Os checkpoints posteriores do checkout principal passaram na verificação. Configurações privadas, dados reais, dumps, logs locais e chaves ficam fora do patch e da branch.
