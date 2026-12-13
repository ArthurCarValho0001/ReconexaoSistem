# T10 — Implementação técnica do 3FM com Propósito (13/12/2026)

**Base:** [especificação T10](../T10_3FM_ESPECIFICACAO.md), decisão D31, branch `feature/t10-3fm` a partir de `main` 1fb907f.
**Estado:** estrutura técnica completa e testada com dados sintéticos no PostgreSQL Test.
O instrumento definitivo (40 perguntas e alternativas), a matriz final pergunta → dimensão → pilar,
as devolutivas específicas e os vetores finais **não foram recebidos**. Por isso P08 continua parcial,
C23/C24 continuam sem aceite e nenhuma configuração real foi publicada.

## 1. O que foi implementado

### Motor de cálculo (`ThreeFmEngine.cs`)
- R = 100 × Σ(r×p) / (4 × Σp), escala 0–4, peso padrão 1, pesos positivos até 100 com até 4 casas.
- Normalização separada por dimensão e por pilar, inclusive com quantidades diferentes de perguntas.
- Item invertido só quando marcado na configuração (4 − r); nunca inferido.
- `decimal` no servidor; numerador e denominador preservados no resultado.
- Exibição com 2 casas e `MidpointRounding.AwayFromZero`; classificação pelo valor não arredondado,
  por multiplicação cruzada (100·N ≥ limite·D), sem arredondamento prematuro.
- Quando a exibição arredondada coincide com uma fronteira (ex.: 19,996 → 20,00 em Despertar), o resultado
  marca `roundedAtBoundary` e a tela explica a classificação.
- Destaques e oportunidades por comparação exata de razões; empates reais mantêm todos os itens.
- Cinco faixas aprovadas com os textos exatos de D31; limite inferior inclusivo, 100 inclusivo.
- Rejeita respostas incompletas, alternativa desconhecida, pergunta inesperada, múltiplos valores,
  denominador zero e configuração inválida.

### Configuração parametrizada e versionamento
- Rascunho por formulário cadastrado, validação, simulação, publicação com confirmação explícita e hash
  do rascunho (evita publicar algo diferente do que foi revisado).
- Versões publicadas imutáveis: trigger PostgreSQL bloqueia UPDATE/DELETE em versões e resultados
  (ERRCODE P3F01). Nova versão vale só para importações futuras; resultados anteriores não são recalculados.
- A versão guarda o hash do snapshot do formulário; se o Google Form mudar, as respostas não são
  calculadas com a versão incompatível.
- Configuração **sintética** só pode ser publicada no ambiente Test com `ThreeFm:AllowSyntheticPublication=true`.
  Em Dev/produção a publicação sintética é recusada (`synthetic_not_publishable`).
- Validação recusa: formulário diferente de 40 perguntas obrigatórias de múltipla escolha (RADIO) sem "Outro",
  dimensões ≠ 5 ou nomes vazios/duplicados, faixas com lacuna/sobreposição/texto vazio, IDs duplicados ou
  ausentes no formulário, pilar inválido, peso não positivo, alternativa sem valor ou fora do formulário,
  dimensão ou pilar vazios, devolutiva com alvo inválido.

### Integração Google Forms e pontuação
- Novo tipo de catálogo `threefm` ("3FM com Propósito"), no máximo uma atividade 3FM.
- Sem versão publicada, a sincronização não importa respostas (`methodology_unpublished`) e o aluno
  não consegue abrir o formulário.
- O cálculo acontece na mesma transação da conclusão: conclusão, resultado e +10 pontos são atômicos.
  Unicidade por aluno/atividade, por conclusão e por revisão; ledger `(UserId, Kind, EventKey)`.
- Reimportação, reenvio e importações concorrentes produzem exatamente um resultado e um lançamento.
  Falha em qualquer página da varredura desfaz tudo.
- Respostas inválidas para a versão ficam em `threefm_answers_invalid`, sem resultado e sem pontos.
- O 3FM não é requisito de progressão; o gate inicial e as regras de acesso não mudaram.

### Telas
- Aluno: título, aviso de finalidade educacional, radar SVG dos 4 pilares com alternativa textual,
  barras com percentual e faixa, cinco dimensões, devolutivas, destaques/oportunidades com empates,
  confirmação dos +10 pontos e estados de carregamento, erro, indisponível, em processamento, pendente
  (sem vínculo Google, sem acesso, formulário indisponível) e bloqueado pelo gate inicial.
  O aluno não vê respostas brutas nem numeradores.
- Administração (menu "3FM com Propósito"): instrumentos cadastrados, rascunho a partir da metodologia
  aprovada (nomes de dimensões e pilares por pergunta ficam em branco para preenchimento), mapeamento
  automático da escala Nunca…Sempre quando as alternativas coincidem, editores de dimensões, faixas,
  perguntas e devolutivas, validação, simulação, publicação, histórico de versões e consulta de resultados
  com numerador/denominador exatos e verificação de integridade.

## 2. Endpoints

Todos os POST exigem sessão e `X-CSRF-TOKEN`. Rotas admin exigem perfil admin; a rota do aluno exige
perfil aluno e passa pelo gate inicial.

| Método e rota | Efeito |
|---|---|
| GET `/api/admin/3fm/forms` | Formulários 3FM cadastrados, versão vigente e rascunho |
| GET `/api/admin/3fm/forms/{id}` | Instrumento lido do snapshot, rascunho, versões |
| POST `/api/admin/3fm/forms/{id}/draft` | Salva rascunho `{definition}`; 400 `definition_invalid` |
| POST `/api/admin/3fm/forms/{id}/draft/discard` | Descarta rascunho (204) |
| POST `/api/admin/3fm/forms/{id}/draft/validate` | `{valid, hash, issues}` |
| POST `/api/admin/3fm/forms/{id}/draft/simulate` | `{answers}` → cálculo; 409 `configuration_invalid`, 422 erro de resposta |
| POST `/api/admin/3fm/forms/{id}/publish` | `{draftHash, confirmPublication}` → 201; 400 `publication_confirmation_required`; 409 `form_not_active`, `draft_changed`, `configuration_invalid`, `synthetic_not_publishable` |
| GET `/api/admin/3fm/versions/{id}` | Configuração publicada |
| POST `/api/admin/3fm/versions/{id}/simulate` | Simulação com a versão publicada |
| GET `/api/admin/3fm/results?registrationId&after&limit` | Resultados paginados |
| GET `/api/admin/3fm/results/{id}` | Detalhe com numerador/denominador, integridade e pontos |
| GET `/api/student/3fm` | Somente o próprio aluno: `completed`, `pending`, `processing`, `unavailable`, `not_configured` |

## 3. Migração

`20261213194040_ThreeFmMethodology` (aditiva): tabelas `ThreeFmDrafts`, `ThreeFmVersions`, `ThreeFmResults`,
índices únicos, inclusão de `threefm` nas constraints de tipo de atividade, conclusão e origem de pontos,
índice parcial que limita a uma atividade 3FM, função e triggers de imutabilidade.
Nenhum registro existente é alterado ou removido. Aplicada somente no PostgreSQL **Test**.
O Dev persistente **não** foi migrado: a migração deve ser aplicada depois do merge, com backup prévio,
como nas entregas anteriores.

## 4. Testes executados (13/12/2026)

| Verificação | Resultado |
|---|---|
| Build .NET (warnings como erro) e `npm run build` | sem erros ou avisos |
| Testes 3FM (motor + integração no PostgreSQL Test) | 53/53 |
| Suíte .NET integral | **259/259** (era 206 antes desta entrega) |
| Playwright integral com API real em Test | **55/55** (inclui 8 do 3FM) |
| `dotnet list package --vulnerable --include-transitive` (API, testes, fixtures E2E) | nenhum pacote vulnerável |
| `npm audit` (frontend) | 0 vulnerabilidades |

Cobertura dos testes 3FM: vetores 0/25/50/75/100, 20 zeros + 20 quatros, oito itens = 75%, pesos [1,3] = 25%,
invertido, fronteiras e ±0,01, 12,345 → 12,35, fronteira mascarada, empates reais e mascarados,
dimensões com quantidades diferentes, 18 configurações inválidas, instrumento com 39 perguntas/"Outro"/caixa
de seleção, fluxo completo de importação, privacidade A/B/anônimo/admin, reimportação e reenvio idempotentes,
imutabilidade por SQL direto, nova versão sem recálculo, CSRF, publicação sintética recusada fora de Test,
segunda atividade 3FM recusada, concorrência e rollback por falha de página.

Ajustes feitos durante a regressão: o inventário de rotas passou a contar os 12 endpoints novos (todos
conferidos pela política de perfis), e três specs antigos abriam um segundo contexto fixo em
`https://localhost:5173`; agora seguem `RECONEXAO_UI_URL`.

### Navegador (Chrome, API real em Test, desktop 1440 e celular 375)
- Aluno A: relatório completo, radar, barras, faixas, devolutivas, +10 pontos; sem rolagem horizontal no celular.
- Aluno B (sem inicial): API responde 403 `initial_required`; a tela mostra o bloqueio como estado, sem dados de A.
- Admin: cópia de versão para rascunho, validação acusa peso 0, correção, simulação, publicação com
  confirmação, histórico de versões e detalhe do resultado de A.
- Console e rede: só os esperados (401 de `/api/auth/session` antes do login e o 403 de B).

## 5. Proposta técnica pendente de decisão

A especificação não define como as cinco dimensões se agregam nos quatro pilares. A implementação vincula
**cada pergunta** a uma dimensão e a um pilar e aplica aos pilares a mesma fórmula normalizada das dimensões.
Isso não inventa nomes nem associação oficial: os campos ficam vazios até a matriz final. Se a coordenação
decidir outra agregação (por exemplo, pilar como média das dimensões), o motor precisa de ajuste antes da
publicação real.

## 6. Procedimento para cadastrar o instrumento definitivo

1. Criar o Google Form com as 40 perguntas obrigatórias de múltipla escolha única, sem opção "Outro",
   na conta proprietária já autorizada.
2. Em **Google Forms** (admin), cadastrar o formulário com o tipo "3FM com Propósito" e sincronizar.
   Respostas não são importadas enquanto não houver versão publicada.
3. Em **3FM com Propósito** (admin), criar o rascunho a partir da metodologia aprovada.
4. Preencher conforme a matriz da coordenação: nomes das cinco dimensões; para cada pergunta, dimensão,
   pilar, peso, direção (invertida só quando aprovado) e valor 0–4 de cada alternativa; devolutivas
   específicas por pilar/dimensão e faixa. Manter "configuração sintética" **desmarcado**.
5. Validar e corrigir todos os apontamentos.
6. Simular com os vetores finais aprovados e comparar com os resultados esperados; registrar a comparação.
7. Publicar marcando a confirmação. A versão fica imutável.
8. Prova real: aluno com vínculo Google responde; sincronizar; conferir resultado, +10 pontos únicos,
   reimportação sem duplicação e privacidade entre alunos. Só então avaliar C23/C24.

## 7. Pendências que continuam abertas
- P08: 40 perguntas/alternativas, matriz final, decisão de agregação, devolutivas específicas e vetores finais.
- C23/C24: sem aceite até a configuração real e a prova Google.
- Migração do Dev após merge autorizado (com backup).
- Rascunho/retomada no próprio Google Forms dependem do Google e precisam de prova real.
- Limite conhecido: o trigger de imutabilidade impede alterações pela aplicação e por SQL comum, mas
  uma sessão com acesso direto ao banco pode ativar a chave de limpeza de teste. Em produção, avaliar
  restringir DELETE nessas tabelas ao papel de manutenção (decisão de operação, T12/T13).
