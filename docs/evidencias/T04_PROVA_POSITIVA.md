# T04 — prova positiva real

Data: 04/11/2026. Estado: VALIDADO_INTEGRACAO para prova positiva A/deduplicação.
T04 segue IMPLEMENTADO/VALIDADO_LOCAL com integração real parcial, sem conclusão
integral ou ACEITO. Branch task/t04-forms-prova; base HEAD
56d4d92d6cebe2e53a42734e2f24f3acd3972e50, sem novo commit.
Autor: Codex principal; ambiente Development/dev persistente, Google real.
Critérios: C10/C25 e importação/idempotência de C11 sem pontuação T05.

## Resultado final

Concluído às **13:59:44 Brasília em 04/11/2026**, após confirmação humana de um
único envio. Consultas Google reais no Development/dev persistente.

| Verificação | Resultado observado |
|---|---|
| Forms pelo backend autenticado | Duas consultas finais HTTP 200, synced; cada uma imported=0, revised=0, unchanged=1, pending=0 |
| Resposta real | Uma importação, uma revisão, state associated |
| Autor | Exclusivamente usuário local A; respondentEmail igual ao vínculo Google verificado esperado com dois `o` |
| Atividade/versão | t04-forms-prova / 1; active, snapshot VERIFIED intacto |
| Completude | Cinco perguntas obrigatórias, todas com resposta não vazia |
| Leitura | Admin 200; anônimo 401; aluno A 403; aluno B 403 |
| Deduplicação | Mesmos IDs interno/externo, hash, ciphertext e revisão; nenhuma nova linha |
| Preservação | Vínculos, contas/senhas, snapshot e status autorizado da proprietária preservados; LastError null |

Worker importou às 13:49. Reavaliação técnica auditada como
response_timestamp_precision_reassessed às 13:59:14, sem associação via SQL ou
alteração do payload original. Zero pendências desta resposta. Nenhuma resposta
privada, token ou segredo exposto; sem pontos T05, commit/push/merge ou produção.
Logins de teste usaram contas fictícias existentes, autenticação/CSRF normais
e logout ao final. Pela regra de sessão única, podem encerrar sessões anteriores
dessas contas. Senhas não foram redefinidas.

## Comandos e revisão

- Backend: `dotnet build Reconexao.slnx --no-restore --disable-build-servers -m:1`
  passou com zero avisos/erros.
- Backend: `node scripts/local.mjs test --filter FullyQualifiedName~GoogleIntegrationTests`
  passou **19/19**, incluindo 13 regressões novas de precisão, nanossegundos,
  diferenças reais, conteúdo/revisões e preservação dos gates.
- Segurança: revisão estática aprovada do ajuste delimitado; não executou testes
  nem acessou dev, Google, respostas ou segredos.
- QA: aprovação documental da prova positiva parcial, sem bloqueador encontrado;
  revisão estática, sem repetir verificações reais do principal ou acessar dados.
- Principal: `node scripts/local.mjs api-google` e
  `node local-data/t04-positive-check.mjs`. Verificador local ignorado usa HTTPS
  com CA validada, API autenticada e SQL somente leitura; saída sanitizada.
- Primeira execução verificou associação/permissões/dedup, mas comparação de
  preservação falhou pela ordem variável das linhas SQL após logins. Verificador
  corrigido para ordenar por ID; segunda execução passou integralmente. Não houve
  falha ou alteração de vínculo/resposta.
- `git diff --check` passou. Suítes antigas não foram repetidas.
- Saúde final por HTTPS com certificado validado: API /health/ready 200 e UI 200.
  Consulta auxiliar de sockets por CIM foi indisponível no sandbox; verificação
  HTTP confirmou disponibilidade sem depender desse inventário.

A correção aceita somente contraste bruto 0/3→6/9 dígitos no mesmo milissegundo,
criação <= envio. Reavalia apenas edited_policy_pending sem autor, hash intacto
e exatamente uma revisão correspondente; reaplica todos os gates. Preserva JSON
original e timestamps. Conteúdo alterado, outras pendências e múltiplas revisões
não são promovidos automaticamente. É compatibilidade operacional na prova
controlada com edição desabilitada, **não garantia Google de truncamento nem
prova de inexistência de edição submilissegundo não observada**. P05 permanece aberta.

## Cenários após esta prova

| Estado | Cenários |
|---|---|
| EXECUTADO REAL | Consentimento proprietária, cadastro/VERIFIED v1, baseline vazio, vínculo A, resposta real completa associada a A, leitura admin e negação anônimo/A/B, reprocessamento sem duplicação |
| EXECUTADO LOCAL/SIMULADO | Regressões desta correção 19/19; suítes anteriores permanecem registradas em T04_IMPLEMENTACAO, sem convertê-las em prova Google real |
| PENDENTE REAL | Vínculo/resposta B e isolamento; conta divergente/não vinculada; paginação com volume real; falha/reinício/retomada; revogação/rea autorização proprietária; nova versão/cópia e mudança de estrutura; rascunho/retomada Google; muitos Forms/cotas |
| PENDENTE REAL / BLOQUEIA C13 | Day antes/depois do dia de Brasília por link direto e aba aberta na virada; comprovar bloqueio no Google além do importador |
| BLOQUEADO POR DECISÃO | P03 rotas/gate antes do inicial; P04 30 dias ou 720h; P05 histórico/edição por instrumento; P06 associação atrasada/troca de vínculo/retomada/operação em escala |

T04 não concluída e sem ACEITO. T05/pontos e cálculo 3FM fora desta prova.
Não executar novos envios, revogações ou mudanças Google automaticamente.

## Histórico intermediário (superado pelo resultado acima)

## Recepção real e investigação técnica antes da conclusão

Arthur confirmou envio de UMA resposta. Leitura dev às 13:50:36 Brasília de
04/11 encontrou uma importação, uma revisão, Form active e LastError null;
consulta Google concluída às 13:49:00. Resposta criada às 13:48:50.102 e último
envio às 13:48:50.102977 Brasília. Valores privados não foram exibidos.

O importador classificou como edited_policy_pending por comparar timestamps
com igualdade exata, apesar de a prova ter um único envio e edição desabilitada
por conferência humana. A API documenta formatos fracionários variáveis, mas não
garante que dígitos diferentes representem o mesmo instante. Portanto não alegar
timestamps iguais ou ausência universal de edição com base só nos horários.
[Contrato oficial FormResponse](https://developers.google.com/workspace/forms/api/reference/rest/v1/forms.responses).

Backend e segurança acionados para ajuste restrito de compatibilidade no caso
observado: criação sem fração ou com três dígitos e último envio com fração mais
precisa, no mesmo milissegundo, criação <= envio. Timestamps originais e checks de
pré-vínculo/pré-cadastro/dia preservados. Precisões iguais divergentes, diferença
maior, conteúdo alterado ou múltiplas revisões continuam pendentes. Reclassificar
somente a pendência técnica com hash idêntico, uma revisão correspondente e demais
gates válidos; nenhuma associação manual no banco ou regra geral de edição P05.
API dev pausada para build/testes; nenhum vínculo ou conteúdo da resposta alterado.
Resultados finais serão registrados após testes e novo processamento real.

## Endereço esperado e preservação

Arthur retificou explicitamente nesta etapa o endereço esperado de A para o
endereço com dois `o` no final da parte local. Essa instrução substitui a intenção
anterior de endereço com um `o` somente para os dados desta prova. Histórico da
manutenção anterior permanece na evidência T04_IMPLEMENTACAO; não reexecutá-la.

Consulta sanitizada ao dev confirmou exatamente um vínculo de aluno local A,
igual ao endereço agora esperado, issuer Google normalizado correto e linkedAt
04/11/2026 13:40:49 Brasília, posterior à manutenção. Auditoria google_linked
e tentativa usada presentes. Vínculo atual preservado integralmente; não houve
novo login local/OAuth, remoção ou atualização do vínculo pelo agente nesta etapa.
Identidade/sub/e-mail completo e tokens não são reproduzidos nesta evidência.

## Baseline antes da única resposta

Conferência de metadados às 13:45:03 Brasília. Link do Form confirmado em consulta
separada ao responderUri do snapshot recebido da Forms API, sem mudar publicação.

| Verificação | Resultado real / classe |
|---|---|
| API /health/ready e interface | 200/200, HTTPS com certificado validado |
| Proprietária | authorized, autorização original preservada |
| Form | t04-forms-prova, versão 1, proof, active; Form ID confere com o recebido |
| Estrutura | Snapshot VERIFIED, cinco itens/perguntas obrigatórias |
| Operação de consulta/worker | Sincronizações concluídas às 13:38:51 e 13:43:56 Brasília; form_sync_completed persistidos, LastError null |
| Respostas Google no baseline | Zero na consulta real de 13:43:56; Watermark null implica listagem sem filtro temporal |
| Banco para o Form | Zero importações, zero pendentes, zero revisões |
| Vínculo A | Um, correspondente ao endereço retificado; preservado |
| Novo envio | NÃO EXECUTADO, depende de Arthur no Form |
| Associação/completude real não vazia | NÃO EXECUTADO, depende da submissão |
| Autorizações de consulta e reprocessamento da mesma resposta real | NÃO EXECUTADO nesta prova positiva, serão verificados após envio |

Nenhuma configuração ou suíte já comprovada foi refeita. Somente leituras técnicas
de saúde/metadados/auditoria e atualização documental. Nenhuma resposta enviada,
payload privado exposto, ponto implementado ou commit/push/merge/publicação.

## Próxima ação humana e continuação autorizada

Fornecer a Arthur o responderUri exato confirmado no snapshot da API; ele abre
com a conta A agora esperada e envia UMA resposta fictícia completa. Aguardar sua
confirmação sem solicitar texto das respostas, códigos, tokens ou URL OAuth.

Após confirmação, consultar pelo backend autenticado, verificar uma resposta real,
associação exclusiva a A/versão1/completude, restrição de leitura admin e negação
aluno/anônimo. Reprocessar o mesmo registro e comparar contagens/IDs em memória,
sem duplicar resposta/revisão. Não enviar outra resposta para testar idempotência.
Somente depois registrar os resultados e listar cenários restantes como executados,
pendentes ou bloqueados; C11 de pontos continua fora do escopo T04.
