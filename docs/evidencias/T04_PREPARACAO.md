# Evidência T04 — preparação da prova e contrato

- Estado: PREPARAÇÃO DOCUMENTAL; integração A FAZER. Não IMPLEMENTADO,
  VALIDADO_LOCAL funcional, VALIDADO_INTEGRACAO ou ACEITO para T04.
- Data/autor: 01/11/2026, Codex principal; autorização limitada à preparação.
- Branch: `task/t04-forms-prova`; base e HEAD sem commit novo:
  `56d4d92d6cebe2e53a42734e2f24f3acd3972e50`.
- Requisitos: R14–R20/R28/R32; decisões D08–D14/D16; critérios
  C09/C10/C11/C12/C13/C15/C25 planejados, não aprovados por esta evidência.
- Alterações: somente documentação; [plano](../T04_FORMS_PROVA.md), estado, plano de
  entregas, integrações, contratos, pendências e esta evidência. Sem migrations,
  fixtures, código, pacotes, banco, contas Google, endpoints públicos ou serviços pagos.
- Ambiente: repositório local Windows/PowerShell. Fontes oficiais Google consultadas
  por ferramenta web em 01/11/2026; referências junto às afirmações no plano.

| Teste / comando ou passos | Resultado real | Evidência sanitizada |
|---|---|---|
| `git status --short --branch`, `git status --porcelain=v1` antes de editar | PASSOU | `main...origin/main`, sem mudanças rastreadas/não rastreadas; não se afirma inspeção de arquivos ignorados |
| `git rev-parse HEAD`, `git log -5 --oneline`, `git show --no-patch --format=fuller 56d4d92d6cebe2e53a42734e2f24f3acd3972e50` | PASSOU | HEAD é o commit solicitado, merge PR #4 de task/t03-relatos, pais `27c4a86` e `b962a3b`; T03 integrada no histórico local |
| `git switch -c task/t04-forms-prova` | PASSOU | Branch criada da main limpa; sem fetch/atualização remota nesta execução |
| Leituras AGENTS, FLUXO, estado/decisões/requisitos/regras/escopo/integrações/contratos/pendências, plano, critérios, execução, template, prompt e papéis TOML | PASSOU | Primeira saída teve mojibake/truncamento; leituras seguintes em UTF8 e saídas delimitadas forneceram referências; sem inferir regras históricas |
| Pesquisa Google oficial | PASSOU para consulta documental | APIs, identidade, cotas e fechamento nativo atuais; não é prova de funcionamento na conta de Arthur |
| `git check-ignore local-data/google-forms-prova/client-vinculo.json local-data/google-forms-prova/client-proprietario.json local-data/google-forms-prova/tokens.json` | PASSOU | Três caminhos retornados como ignorados; arquivos não criados e nenhum valor lido |
| `git diff --check` após documentação | PASSOU | Saída vazia, exit 0 |
| Revisão QA e segurança + revalidação | PASSOU para leitura documental delimitada | Achados abaixo incorporados e conferidos; nenhum cenário funcional executado |
| Builds, testes locais, callbacks e importação | NÃO EXECUTADO | Preparação não altera código; callbacks/leitor ainda não implementados |
| G01–G12 do plano (incluindo G08b) com Google real | NÃO EXECUTADO | Dependem de configuração futura e implementação mínima autorizada; sem acesso à conta Google |
| C13 integral | BLOQUEADO para aceite | Falta comprovar janela real no Google por link direto/aba aberta; fechamento nativo é candidato, não resultado |
| C15 integral | BLOQUEADO para aceite | P03/P04 sem decisão; gate/fronteira de acompanhamento não implementados |
| C11 integral/pontuação | NÃO EXECUTADO | Importação planejada; ledger/pontuação pertence a T05, fora do escopo |

## Delegações reais aguardadas

Máximo de dois subagentes simultâneos, sem edição por especialistas e sem subdelegação.
Tipos exatos reconhecidos; nenhum fallback para papel genérico. Principal único editor.

| Ordem / agente | Responsabilidade delimitada | Retorno real |
|---|---|---|
| Par 1 — `/root/pesquisa_forms`, tipo pesquisador | Fontes oficiais atuais, capacidades/cotas, opções locais, identidade e Day | Consulta real; recomendou polling, enumerou cotas atuais, ausência de sub e limites de versão. Não configurou Google |
| Par 1 — `/root/contrato_backend`, tipo backend | Vínculo OIDC e consentimento proprietário, cookie Strict, importação/retomada/dedup | Análise de docs/código; propôs callback candidato + confirmação same-origin e worker interno. Sem edição/teste |
| Par 2 — `/root/revisao_seguranca`, tipo seguranca | Cadeia de identidade e confiança, confirmação da sessão, dados/segredos | Dois ajustes delimitados; incorporados e revalidados por leitura com PASSOU documental |
| Par 2 — `/root/revisao_qa`, tipo qa | Seis entregáveis, critérios, cenários e lacunas da prova | Três ajustes delimitados; incorporados e revalidados sem lacuna adicional nos pontos, sem teste real |

Principal complementou pesquisa com anúncio oficial de janeiro/2026 do fechamento
nativo por data/hora e transmitiu a descoberta ao pesquisador. Não se manteve a
inferência de que apenas gatilhos poderiam fechar o Day. O resultado consolidado
continua exigindo prova de início/fim, fuso e aba já aberta.

## Achados e revalidação

- QA, médio: checkpoint/watermark por página poderia perder respostas sem ordenação
  garantida. Contrato agora separa cursor de paginação e avanço temporal somente ao
  fim da varredura; G06 inclui timestamps iguais e ordem não presumida. QA revalidou.
- QA, baixos: caminho positivo C10 e fronteiras Day pouco explícitos. G01 agora usa
  e-mail local diferente do Gmail e confirma associação A/B; G10 define começo
  incluso e fim excluído. QA revalidou os dois pontos.
- Segurança, médio: mudança VERIFIED→digitado→VERIFIED entre polls pode conservar
  hash final e não ser detectável. Plano explicita confiança na operadora, limitação
  e quarentena de intervalo conhecido; G08b prova esse limite. Segurança revalidou.
- Segurança, baixo: confirmação precisava explicitar tentativa opaca, sessão/purpose,
  conta candidata visível e consumo atômico. Contrato complementado e revalidado.
- Ferramenta: páginas oficiais tentadas `api-specific-auth`, `authorizing`, `authorize`
  e `configure-oauth-consent` tiveram retorno de inacessibilidade em consultas do
  principal/pesquisador. Fontes oficiais alternativas acessíveis (retrieve, REST,
  OAuth e Audience) fundamentam o plano; não se afirma leitura dessas páginas falhas.

## Limitações e reprodução

Serviços reais: somente consulta pública a documentação. Nenhuma chamada OAuth/Forms
autenticada, conta alterada, formulário criado, endpoint publicado ou banco iniciado.
Nenhum mock/fixture implementado; não há demonstração nova com interface testável.
Contas/senhas locais T02/T03 não foram consultadas ou redefinidas nesta preparação.

Arthur seguirá a seção de configuração em [T04_FORMS_PROVA](../T04_FORMS_PROVA.md):
projeto de teste, Forms API, OAuth Web/Testing, proprietária e respondentes fictícios,
coleta VERIFIED e segredo local ignorado. Não enviar valores no chat. Callbacks
documentados ainda não funcionam; consentimento pela aplicação e cenários reais
aguardam execução futura expressamente autorizada. P03–P06 continuam abertas;
P11 também impede extrapolar teste fictício para uso real sem política de retenção.

Sem T05/pontos/3FM, commit, push, merge ou contratação. A tarefa termina no plano e
nas instruções. T04 não concluída e nenhum aceite do cliente presumido.
