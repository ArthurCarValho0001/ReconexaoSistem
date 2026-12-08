# T04 — consolidação e paginação Google real

- Estado: VALIDADO_INTEGRACAO somente nos subcenários registrados; **sem aceite
  integral T04**. Arthur conferiu positiva B, sem ampliar esse aceite.
- Data/autor: 05/11/2026, Codex principal. Branch task/t04-forms-prova,
  HEAD 56d4d92d6cebe2e53a42734e2f24f3acd3972e50, sem commit/push/merge.
- Critérios: avanço C25/importação completa; suporte C11; consolidação C09/C10/
  C11/C12/C13/C15/C25 em [matriz atual](../T04_CRITERIOS_CONSOLIDADOS.md).
- Alterações: sonda local ignorada e documentação; **nenhuma alteração no código
  da aplicação**, schema, dados existentes, configuração Google ou vínculos.
- Ambiente: Development/dev persistente, Windows, .NET 10; Forms API real com
  autorização atual da proprietária; banco exato 127.0.0.1:55432/reconexao_dev.

## Testes novos autorizados e executados

| Teste/comando | Resultado real | Evidência sanitizada |
|---|---|---|
| node local-data/t04-pagination-preserve.mjs before | PASSOU | Dois vínculos, três importações, três revisões; hashes de contas/owner/form/respostas guardados localmente |
| dotnet restore local-data/t04-read-probe/Probe.csproj --ignore-failed-sources | PASSOU | Projeto local reutiliza referências da aplicação; sem serviço/fornecedor/endpoint novo |
| Build da sonda --no-restore | PASSOU ao final, zero avisos/erros | Primeira compilação recusou chamada DPAPI sem guard Windows dentro do callback; guard corrigido, sem desabilitar analisador/proteção |
| dotnet run --no-restore --project local-data/t04-read-probe/Probe.csproj | PASSOU Google real, 20:09:47 Brasília | pageSize1, sem filtro, quatro páginas [1,1,1,0]; três IDs únicos, zero repetidos; IDs/hashes canônicos iguais aos três importados |
| node local-data/t04-pagination-preserve.mjs after | PASSOU 20:10:09 | Contas, vínculos, owner, Form, respostas e revisões iguais por hash; B antiga ainda unlinked/autor nulo, uma pendência |
| node local-data/t04-admin-real-pagination.mjs | PASSOU 20:10:36 | limit1, três páginas [1,1,1], cursor final nulo; IDs/estados/autores iguais ao banco; linhas/revisões preservadas |
| git diff --check | PASSOU | Arquivos locais/resultados ignorados, sem commit/push/merge |

Paginação externa era lacuna real, antes coberta só por fixtures. Agora o volume
humano existente permite esse teste sem criar respostas artificiais. Paginação
administrativa também usou os três registros reais e não foi repetição da prova
positiva A/B. Não houve novo sync/importação, envio, vínculo ou alteração Google.

## Segurança e preservação da sonda

Sonda não inicializa WebApplication/worker/importador. Conexão dev restrita,
transação RepeatableRead marcada READ ONLY antes dos SELECTs. Reutiliza keyring
Google DPAPI existente com DisableAutomaticKeyGeneration e apenas Unprotect.
Token válido usado somente em memória; se expirado, encerraria sem refresh/grant.
GETs por GoogleTransport para host fixo, com limite/ciclo de páginas e timeout;
retries de leitura 429/5xx são limitados, não adicionam mutações.

Somente contagens, estados e comparações booleanas foram exibidos. Nenhum token,
sub, corpo de resposta, link de edição ou identificador externo registrado.
IDs/hashes foram comparados em memória usando a mesma canonicalização do importador.
Resultado/fonte em local-data ignorado, não em documentação versionável.

API admin usa sessão/CSRF normais e HTTPS com CA validada; logout ao final.
Não há login A/B ou OAuth pelo agente. Sua sessão não foi usada para enviar dados.

## Limites e revisões

- Prova **real Google** de quatro páginas com pageSize1, inclusive página vazia.
  Não é prova de ciclo multipágina do worker configurado pageSize100.
- Schema conferido antes/depois; Google não fornece fotografia transacional das
  respostas nesta paginação. Os conjuntos conferiram na observação registrada.
- Casos de falhas/cancelamento/concorrência/versões/Day dos 22 testes anteriores
  permanecem evidência local; não foram repetidos ou reclassificados como Google real.
- Segurança revisou estáticamente a fonte e liberou leitura delimitada; não leu
  credenciais/resultados privados nem executou a sonda. QA revisa a classificação
  e os documentos sem executar testes ou acessar Google/dev.
- Revalidação final de QA e segurança aprovada por leitura. QA pediu precisão
  sobre teste de colisão Google entre alunos (não executado); segurança pediu
  explicitar cadastro Day pela API administrativa existente, pois UI só cadastra
  proof. Ambos os esclarecimentos incorporados, sem implementação adicional.
- Não houve ensaio de queda abrupta de processo, indisponibilidade Google, Day,
  v2 real, mudança de estrutura real ou conciliação P06 nesta rodada.

## Próximos passos e bloqueios

[Matriz de critérios e P03–P06](../T04_CRITERIOS_CONSOLIDADOS.md) distingue ações
humanas, decisões mínimas e pendências adiáveis. [Day](../T04_DAY_PROVA_REAL.md)
é somente roteiro, exige cópia e data combinadas antes de qualquer configuração.
P03/P04 bloqueiam C15; C13 exige prova externa; C12 exige cópia/versão real.
P05/P06 continuam sem decisão; a proposta de conciliação não foi aprovada ou
implementada. B antiga fica pendente; dados/vínculos preservados. Sem T05.
