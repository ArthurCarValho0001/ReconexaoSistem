# Homologação independente — formulários nativos (PR #13)

- Estado: AUDITADO / CORRIGIDO / VALIDADO_LOCAL. Sem aceite formal, sem deploy.
- Data: 14/12/2026 (America/Sao_Paulo). Executor: Claude Code, checkout `ReconexaoSistem-Claude`.
- Base auditada: `origin/main` em `ad91c2ed22fcd71f55fa3ac6955aeb4a6b4d3fd7` (merge do PR #13). Branch de correção: `homologacao/formularios-nativos`.
- Documentos lidos: FORMULARIOS_NATIVOS, FORMULARIOS_NATIVOS_RASTREABILIDADE, HANDOFF_FORMULARIOS_NATIVOS, RETIRADA_FORMS_D33, DECISOES D31–D33, REGRAS_NEGOCIO, CONTRATOS_API, T10_3FM_ESPECIFICACAO.
- Restrições respeitadas: PR #12 não mergeado; nenhuma integração Google reintroduzida; banco Development não recebeu escrita (somente leitura `BEGIN READ ONLY`: 18 migrations, 2 rascunhos de demonstração, 0 envios); processos de demonstração do Codex em 5011/5183 não foram tocados.
- 3FM: validação apenas técnica e com instrumento sintético. Nenhum aceite metodológico de C23/C24 é atribuído enquanto instrumento/matriz/vetores oficiais não forem homologados.

## Ambiente

| Item | Configuração |
|---|---|
| Navegação real | Google Chrome via Playwright 1.64.1, 1440×900 e Pixel 7 (412×915), console/rede/erros JS monitorados |
| API de homologação | `https://localhost:5021`, ambiente Test, banco temporário isolado `reconexao_homolog_*` no cluster Test (55433), removido ao final |
| Frontend | Vite 5193 → 5021; Vite 5203 para as suítes E2E |
| Regressão E2E | API Test em 5041/5031 contra `reconexao_test`; nativo real em banco temporário próprio |
| Dados | Somente contas e conteúdos fictícios (`*@example.test`, instrumentos marcados como sintéticos) |

Capturas e logs locais (não versionados): `local-data/homolog/evidence/` e `local-data/native-e2e/artifacts-1797254953684`.

## Navegação real — administrador

| Cenário | Resultado |
|---|---|
| Criar formulário nas 5 categorias pelo editor (inicial, acompanhamento, Day, exercício, 3FM) | PASSOU |
| Seis tipos de pergunta no mesmo exercício | PASSOU |
| Adicionar, descer e remover alternativas (X,Y,Z → Y,X) | PASSOU |
| Reordenar perguntas; tornar pergunta opcional em exercício; obrigatoriedade forçada nas demais categorias | PASSOU |
| Validação: escala mín ≥ máx, Day com 4 perguntas, simulação incompleta | PASSOU (mensagens específicas) |
| Pré-visualização e simulação sem efeitos oficiais | PASSOU |
| Publicação; versão publicada bloqueada no editor | PASSOU |
| Agendamento (`Disponível a partir de` futuro) | PASSOU — aluno vê “fora do período” |
| Nova versão, duplicação, arquivamento | PASSOU |
| 3FM pelo editor: 5 dimensões, 40 perguntas, valores 0–4, peso 2 e inversão, devolutiva personalizada | PASSOU |
| Consulta de respostas e exportação CSV | PASSOU |
| Lista admin em 390 px sem rolagem horizontal | PASSOU |

## Navegação real — aluno

| Cenário | Resultado |
|---|---|
| Gate: antes do inicial, catálogo/pontos/acompanhamento retornam 403 | PASSOU |
| Autosave e retomada em outro navegador (nova sessão encerra a anterior, D20) | PASSOU |
| Envio definitivo +10; draft após envio 409; replay 200 sem novos pontos; leitura sem respostas brutas | PASSOU |
| Acompanhamento: 30 dias − 5 min indisponível; 31 dias disponível e concluído | PASSOU (datas ajustadas só no banco temporário) |
| Reconexão Day na data de Brasília, +10; aluno B sem Day mantém catálogo e demais áreas | PASSOU |
| Exercício pelo módulo (Conteúdos), módulo II negado no nível I | PASSOU |
| 3FM em 8 etapas, radar, barras, histórico próprio; desktop e celular | PASSOU |
| Conferência manual do cálculo (peso 2 invertido): geral 156/164 = 95,12%; Fé 36/44 = 81,82%; Dimensão 1 28/36 = 77,78% | PASSOU |
| Progressão: 200 pontos liberam Reconexão II e o exercício do módulo II | PASSOU |
| Arquivado com rascunho em andamento recusa envio; conclusão anterior preservada | PASSOU |
| Nova versão publicada durante preenchimento: versão iniciada continua; conclusão vale para a atividade | PASSOU |
| Sem rolagem horizontal em 412 px | PASSOU |

## Segurança e integridade (API real + PostgreSQL)

| Verificação | Resultado |
|---|---|
| Anônimo em rotas admin/aluno/exportação | 401 |
| Aluno criando, publicando, consultando respostas ou exportando | 403 |
| Admin em rota de aluno | 403 |
| POST sem CSRF ou com token falso | 400 |
| Rascunho de B invisível para A; histórico 3FM somente próprio | PASSOU |
| Alternativa desconhecida, múltiplas em escolha única, escala fora do intervalo, chave extra | 400 |
| Campos `points`, `weight`, `result`, `userId` injetados no envio | ignorados; +10 exato |
| 12 envios simultâneos do mesmo aluno | 1 conclusão, +10 único |
| Edição de versão publicada pela API | 409 |
| Revisão desatualizada; exclusão de versão com histórico | 409 |
| CSV: `=`, `+`, `-`, `@`, tab, CR, espaço inicial, título com fórmula, aspas | neutralizado com `'` e aspas duplicadas; anexo `text/csv` |
| Corpo > 512 KiB com e sem `Content-Length` (chunked) | 413 pelo middleware antes do endpoint |
| UPDATE de conteúdo publicado, UPDATE de resposta enviada, DELETE de versão com envio, voltar arquivado para rascunho (SQL direto) | bloqueados pelos triggers |
| Envios sem conclusão, conclusões sem pontos, pontos/conclusões duplicados | 0 |
| Respostas em texto claro no banco | 0 (Data Protection) |
| Dependência do Google Forms | nenhuma rota, cliente HTTP, OAuth ou menu; só Meet/Zoom de reuniões |

## Defeitos encontrados e correções

| # | Defeito reproduzido | Correção | Teste |
|---|---|---|---|
| H1 | A lista de formulários do aluno mostrava o título de exercícios de módulos do Reconexão II (ou sem vigência), embora o catálogo os ocultasse | `ListStudent` omite itens com motivo `catalog_unavailable`/`access_required` | `StudentListHidesOutOfLevelExercisesAndSubmitReportsAwardedPointsOnce` |
| H2 | Relatório 3FM com empate total mostrava os mesmos quatro pilares como “Destaques” e “Oportunidades” | Exibe “Pilares em equilíbrio”, mesma regra do relatório do PR #12 | `native-forms.spec.ts` (relatório próprio) |
| H3 | Destaques/oportunidades das dimensões eram calculados mas não exibidos (T10_3FM_ESPECIFICACAO, item do relatório) | Exibe “Dimensões em destaque” e “com mais espaço para crescer”, com equilíbrio | `native-forms.spec.ts` |
| H4 | A conclusão não confirmava os +10 pontos (exigido pela especificação do relatório) | `submit` devolve `pointsAwarded`; tela mostra “Conclusão registrada: +10 pontos de progressão.” somente quando houve lançamento | teste .NET acima + `native-real.spec.ts` |
| H5 | Conflitos e indisponibilidades (ex.: duplicar o inicial, rascunho existente, formulário arquivado, fora do Day, acompanhamento antes de 30 dias) apareciam com mensagem genérica, por vezes enganosa (“reabra para carregar a versão atual”) | Mapeamento dos `status` do servidor para mensagens específicas; a lista do aluno informa o motivo da indisponibilidade | verificado no navegador |
| H6 | Lista administrativa não identificava a atividade; cópias e versões apareciam com títulos idênticos | Exibe o identificador da atividade em cada cartão | verificado no navegador |

Observações sem alteração de código:

- O lock global `pg_advisory_xact_lock(72504003)` serializa todas as gravações de formulários. Correto e simples; pode virar gargalo com muitos alunos simultâneos. Recomenda-se medir antes da produção.
- Um Day que reaproveite o mesmo identificador em datas diferentes fica bloqueado pela conclusão anterior. O editor orienta um identificador por data; recomenda-se manter essa prática na operação.
- Duas leituras divergentes iniciais do roteiro (retomada e 3FM) eram artefatos do script de teste (sessão única D20 e espera de carregamento), não defeitos.

## Regressão sobre o SHA auditado e após as correções

| Execução | Antes (ad91c2e) | Depois (branch) |
|---|---|---|
| Build .NET / TypeScript+Vite | 0 avisos/erros / PASSOU | 0 avisos/erros / PASSOU |
| `verify-native-migrations.mjs` | clean 18 / upgrade 18 PASSOU | sem migration nova |
| Suíte .NET + PostgreSQL Test | 175/175 | 176/176 (`homolog-final.trx`) |
| Playwright geral (API/Test reais) | 44/44 | 44/44 |
| Playwright nativo controlado 360/1440 | 30/30 | 30/30 |
| Playwright offline (API parada) | 1/1 | 1/1 |
| Nativo real 1440/390 (banco temporário próprio) | 6/6 | 6/6 |
| `npm audit` / NuGet vulneráveis (incl. transitivos) | 0 / 0 | 0 / 0 |

Diferença de contagem .NET: 277 → 175 conferida pelo diff `07d17e8..d35c03b`. Foram removidos testes de OAuth, transporte, importação, reparo e vínculo do Google, sem equivalente nativo possível. Os comportamentos de domínio continuam cobertos por testes nativos: gate (`GatePreservesAccountHelpAndAuthorizationWithoutExternalForms`), dois Days na mesma data (`DayAndFollowupEnforceCalendarAtServerAndDailyUniqueKey`), concorrência/replay e ledger (`NativeInitialPreservesGateDraftsIdorAndAtomicLedger`, `LedgerFailureRollsBack...`) e histórico arquivado (`ArchivedCompletion...`, `ArchivedUnlinkedResponse...`). Os 32 casos do motor 3FM são idênticos aos do PR #12. As suítes “54/54 catálogo/operação” e “10/10 Home/gate” citadas pelo Codex não existem como configurações no repositório; as suítes versionadas foram todas executadas.

## PR #12 — comparação

- Motor `ThreeFmEngine.cs`: idêntico ao da main, exceto pelos leitores de JSON do Google Forms (`ReadInstrument`, `ExtractAnswers`), que foram retirados por D33. Os testes do motor também são idênticos (32 casos).
- Funcionalidades do PR #12 já cobertas nativamente: rascunho, validação, simulação e publicação versionada da configuração; resultados administrativos; resultado próprio do aluno.
- Lacunas úteis incorporadas nesta branch, apenas de apresentação: equilíbrio de pilares e destaques/oportunidades por dimensão (H2/H3) e confirmação dos pontos (H4).
- Não aproveitável: a migration `20261213194040_ThreeFmMethodology` e suas tabelas, o importador, as rotas `/api/admin/3fm/*`, `GooglePanel` e as fixtures baseadas em respostas do Google. Esses itens conflitam com D33 e com a migration nativa.
- Recomendação formal: encerrar o PR #12 sem merge, como substituído pelo PR #13 e por esta homologação. O fechamento é decisão de Arthur.

## Critérios de aceite técnico

| Critério | Situação |
|---|---|
| 1. Admin cria/edita/ordena/valida em 5 categorias e 6 tipos | VALIDADO_LOCAL |
| 2. Publicado imutável (API e banco); versão/duplicação/arquivo preservam histórico | VALIDADO_LOCAL |
| 3. Simulação sem resposta, conclusão ou pontos | VALIDADO_LOCAL |
| 4. Gate, acompanhamento +30 dias, Day Brasília sem bloqueio, exercícios por nível/vigência | VALIDADO_LOCAL |
| 5. Autosave/retomada, envio definitivo, replay e concorrência sem duplicação | VALIDADO_LOCAL |
| 6. IDOR, CSRF, autorização, manipulação de pesos/alternativas/pontos | VALIDADO_LOCAL |
| 7. CSV seguro | VALIDADO_LOCAL |
| 8. Atomicidade resposta/resultado/conclusão/pontos e preservação histórica | VALIDADO_LOCAL |
| 9. 3FM determinístico com radar/barras/histórico | VALIDADO_LOCAL (técnico); aceite metodológico C23/C24 PENDENTE |
| 10. Regressão integral e auditorias | VALIDADO_LOCAL |

O aceite formal pertence a Arthur. Continuam pendentes o instrumento oficial do 3FM (P08), a política de retenção, a produção e os fornecedores (P09/P10/P12/P19).
