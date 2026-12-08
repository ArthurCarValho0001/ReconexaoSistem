# T04 — prova real B: vínculo, resposta anterior e nova resposta positiva

## Resultado atual — nova resposta após vínculo: prova positiva passou

**05/11/2026, 20:05:17 Brasília. VALIDADO_INTEGRACAO no escopo positivo B.**
Arthur confirmou UMA nova resposta após o vínculo verificado. Conferência real
por API autenticada e banco dev persistente; sem fixture/transporte Google fake.

Antes do envio, a página Google de confirmação oferecia **Enviar outra resposta**,
sem opção de edição acionada pelo agente. Nenhuma configuração foi alterada.
Baseline somente leitura capturado às 20:03:00 Brasília: duas respostas/revisões
e dois vínculos. Hashes privados guardados em local ignorado para comparação.

| Verificação | Resultado real |
|---|---|
| Nova resposta | Novo registro, associado exclusivamente ao aluno local B; respondentEmail corresponde ao vínculo Google B confirmado e único |
| Instantes | Criação/envio posteriores ao vínculo confirmado; resposta antiga não foi substituída |
| Atividade/versão | t04-forms-prova / 1; registro active, snapshot VERIFIED intacto |
| Completude | Cinco perguntas obrigatórias, todas com resposta não vazia |
| Primeira consulta manual | HTTP 200/synced/imported0/revised0/unchanged1/pending0; worker já havia importado a nova resposta |
| Reprocessamento | HTTP 200/synced/imported0/revised0/unchanged1/pending0; mesmos registros, IDs, hashes, ciphertexts e revisões |
| Total | Três importações e três revisões; uma revisão por resposta, nenhuma duplicação |
| A | Vínculo, resposta e revisão originais intactos contra baseline; conta/senha/perfil preservados |
| B antiga | Linha e revisão originais intactas; unlinked/autor nulo, sem associação retroativa |
| Outros dados | Ambos os vínculos, contas/senhas, proprietária e Form/snapshot iguais aos hashes anteriores ao envio |
| Pendências totais | Uma: resposta antiga B. pending0 retornado pelo ciclo não significa total zero |

Comando: `node local-data/t04-b-positive-verify.mjs`, PASSOU. Admin autenticado
com sessão normal/CSRF/HTTPS e CA validada; duas consultas Forms via backend,
leitura administrativa e SQL SELECT. Logout admin ao final; nenhum login A/B ou
OAuth pelo agente. Não reexecutados os testes locais ou restrições de leitura
já aprovadas sem mudança. Script e saída sanitizada em local-data ignorado.

**Prova Google real:** recebimento e associação da nova resposta B, versão,
completude e reprocessamento. **Fixtures:** os 22 casos da rodada anterior
continuam evidência local separada, não fundamentam esta recepção real.
Não foi executada prova de múltiplas páginas Google nesta etapa.

P06 permanece sem aprovação; nenhuma conciliação implementada/executada. T04
integral não concluída/ACEITA. Sem pontos/T05, Day, mudança Google, exclusão,
commit/push/merge ou exposição de tokens, sub, IDs externos e respostas privadas.

## Histórico das etapas anteriores

## Atualização — vínculo humano confirmado, resposta anterior continua pendente

Verificação somente leitura em **05/11/2026 às 19:59:01 Brasília**, após Arthur
concluir autenticação Google e confirmação da candidata. Este resultado substitui
a ausência de vínculo descrita no histórico abaixo, sem mudar o estado da resposta.

| Verificação | Resultado observado |
|---|---|
| Vínculo B | Um vínculo exclusivo de aluno.b@example.test com a conta Google B esperada; issuer Google correto; subject/e-mail sem compartilhamento com outro aluno |
| Confirmação humana | Nova tentativa usada; eventos oauth_started, oauth_candidate e google_linked presentes, associados ao usuário local B |
| Momento do vínculo | 05/11 às 19:55:43 Brasília; posterior ao envio da resposta |
| Vínculo A | Igual ao hash histórico de 04/11; identidade distinta de B |
| Resposta/revisão A | Iguais aos hashes históricos de 04/11; associação A preservada |
| Resposta B | Uma, unlinked e autor nulo; payload cifrado/hash iguais à primeira e única revisão preservada |
| Totais | Três contas, dois vínculos, duas respostas e duas revisões; nenhuma duplicação |
| Outros dados | Contas/senhas/perfis, registro do Form/snapshot/v1 e autorização proprietária iguais aos hashes históricos |

Comando: `node local-data/t04-b-link-verify.mjs`, PASSOU com todas as verificações
booleanas verdadeiras. SQL exclusivamente SELECT; comparação em memória, saída
sanitizada. Script/resultado ignorados pelo Git. Não houve login local, chamada
Forms API, reprocessamento, confirmação OAuth ou escrita de banco pelo agente.
Não foram repetidos os cenários já aprovados de importação/deduplicação.

**P06 continua sem aprovação.** A resposta B anterior ao vínculo não foi associada
retroativamente; permanece unlinked/pendente de eventual regra e execução explícita
futuras. Vínculo confirmado não equivale a conciliação da resposta. T04 continua
parcial, sem ACEITO. Formulário intacto; Day/T05 não iniciados. Sem commit/push/merge.
Nenhum sub, identificador externo, token, código ou conteúdo privado foi registrado.

## Histórico anterior ao vínculo confirmado

- Data: 05/11/2026, verificação concluída às 19:49:12 Brasília.
- Autor: Codex principal. Development/dev persistente, Google real.
- Branch: task/t04-forms-prova; HEAD 56d4d92d6cebe2e53a42734e2f24f3acd3972e50.
- Estado: VALIDADO_INTEGRACAO para recepção/importação B, preservação A e
  deduplicação. Associação positiva B **NÃO VALIDADA**, bloqueada por vínculo ausente.
  T04 integral não concluída/ACEITA.
- Critérios: C10/C25 e importação de C11 sem pontos T05.
- Alterações: somente scripts diagnósticos locais ignorados e documentação;
  sem código de aplicação, migração, Form Google ou vínculo alterado.

## Pedido e resultado real

Arthur confirmou envio completo com a conta B prevista. A resposta recebida pela
Forms API confere com essa conta e possui cinco respostas obrigatórias não vazias,
no registro t04-forms-prova/v1 active/VERIFIED. Contudo não existe vínculo Google
para aluno.b@example.test neste dev. Não considerar a associação comprovada.

| Verificação | Resultado |
|---|---|
| Resposta anterior A | Uma, associated exclusivamente A; linha completa e revisão iguais aos hashes históricos de 04/11 |
| Resposta nova B | Uma, conta respondente B esperada, completa; state unlinked, associatedUserId/author nulos |
| Total persistido | Duas importações e duas revisões, uma por resposta |
| Primeiro sync manual | HTTP 200/status synced/imported0/revised0/unchanged1/pending0 |
| Reprocessamento manual | HTTP 200/status synced/imported0/revised0/unchanged1/pending0; mesmos IDs/hash/ciphertext/revisões |
| Pendências totais no banco | Uma: B unlinked. pending0 do retorno não é contagem total; descreve novas classificações no ciclo |
| Erro da consulta | LastError null; nenhuma falha de Forms após retomada |
| Preservação | Vínculo A, contas/senhas, Form/snapshot/v1 e proprietária authorized intactos; nenhuma associação feita por SQL |

O worker importou B às 19:48:36 Brasília, após a retomada do ambiente. Instante de
criação da resposta B: 05/11 às 19:45:32.755 Brasília. Consultas manuais seguintes
foram incrementais e releram B; A do dia anterior ficou fora do filtro temporal.
Por isso unchanged=1, apesar de a lista administrativa conter duas respostas.
Não é prova de múltiplas páginas externas nem perda de A.

## Divergência do vínculo e auditoria

Somente um vínculo persistido, de A, com issuer Google correto. Para B:

- Tentativa purpose=link com status expired; expiresAt 04/11 15:59:54 Brasília.
- Único evento de B observado: oauth_started, 04/11 15:49:54 Brasília.
- Nenhum evento google_linked nem tentativa usada/confirmada de B no dev consultado.

Isso comprova que o vínculo não foi efetivado neste banco; não identifica por si
só a causa no navegador ou eventual uso de outro ambiente. Não afirmar que houve
confirmação e ela foi apagada, nem atribuir causa sem evidência. Não criar vínculo
ou transferir a resposta pelo e-mail atual.

A resposta atual foi enviada sem vínculo confirmado e permanecerá pendente mesmo
se B vincular posteriormente: conciliação retroativa depende de P06/procedimento
auditado ainda não aprovado/implementado. Não pedir outro envio automaticamente.
Próximo passo humano: conferir ambiente e concluir fluxo de vínculo na conta local
B, verificando candidata e confirmação antes do TTL; depois conferir banco/auditoria.
Isso não autoriza associação retroativa desta resposta nem altera o vínculo A.

## Comandos e dificuldades reais

1. git status: trabalho anterior preservado.
2. node local-data/t04-b-check.mjs inspect: leitura inicial bloqueada porque Docker
   Desktop estava parado; erro privado suprimido. Nenhum estado de teste inventado.
3. Docker existente iniciado oculto; node scripts/local.mjs db-start retomou o
   contêiner/volume existente e ficou healthy. Sem up/recreate/reset/seed/migração.
4. Inspeção voltou a funcionar e detectou ausência do vínculo B; verificador de
   caminho positivo interrompido antes de qualquer alteração/associação.
5. node scripts/local.mjs api-google retomou API com configuração existente.
6. node local-data/t04-b-reconcile.mjs: sync/GET admin/sync com sessão normal,
   CSRF e HTTPS/CA validada; SQL somente leitura; comparações em memória.
7. node local-data/t04-b-audit.mjs: somente estados/eventos/timestamps, sem dados
   protegidos OAuth. Um rascunho de geração deste script teve erro sintático local
   antes de execução SQL; corrigido sem impacto no banco.
8. Scripts e resultados sanitizados em local-data ignorado; nenhuma resposta,
   identificador externo, sub, código, token ou segredo exposto na evidência.

Não foram repetidos testes locais/autorizações já aprovadas. Apenas admin local
autenticado para leitura/sync e logout ao final; nenhum login A/B pelo agente.
Sem formulário alterado, novo envio, Day, revogação, T05, commit/push/merge.

## Pendências

C10 positivo B continua bloqueado por vínculo ausente; recepção real de conta não
vinculada e não associação indevida ficaram demonstradas. P06 impede conciliação
automática. Demais cenários continuam no [roteiro](../T04_CENARIOS_RESTANTES.md),
incluindo paginação externa, cópias/versões, recuperação real controlada e Day.
