# T04 — continuação após a prova positiva

Decisões vigentes posteriores: Arthur aprovou D27–D30 em 05/11. A implementação
segue [T04_P03_P06_EXECUCAO](T04_P03_P06_EXECUCAO.md): gate definido, 30 dias de
calendário Brasília (não720h), sem consulta própria/edição, conclusão única e sem
conciliação retroativa. Propostas divergentes abaixo são somente histórico.

**Histórico da consolidação anterior às D27–D30, após conferência de B por Arthur:**
[matriz de critérios e decisões mínimas](T04_CRITERIOS_CONSOLIDADOS.md),
[roteiro Day objetivo](T04_DAY_PROVA_REAL.md) e
[evidência de paginação real](evidencias/T04_CONSOLIDACAO.md).
Google pageSize1 percorreu quatro páginas [1,1,1,0]; admin limit1 três páginas.
Todos dados/vínculos preservados; B antiga continua pendente. Sem aceite integral.
**As listas e instruções datadas abaixo são histórico; não repetir ações já concluídas.**

Resultado atual 05/11 20:05: **positiva da nova resposta B após vínculo passou**
com Google real, v1/cinco obrigatórias/associação exclusiva e deduplicação.
Três respostas/três revisões; A e B antiga intactos. B antiga segue unlinked,
P06 não aprovada/sem conciliação. [Evidência](evidencias/T04_PROVA_B.md).
Não repetir vínculo/envio positivo A/B sem novo motivo; cenários e instruções
datados abaixo são histórico. Day não iniciado, Form intacto.

Atualização 05/11 19:59: vínculo B agora confirmado por Arthur, exclusivo e auditado;
A histórica intacta. Resposta anterior B preservada/unlinked/sem autor; duas
respostas/duas revisões. P06 continua sem aprovação e não houve conciliação.
[Evidência](evidencias/T04_PROVA_B.md). Não repetir vínculo B ou envio; instruções
de vínculo abaixo são histórico. Day não iniciado, Form intacto.

Atualização de execução em 05/11: B enviada e importada completa, porém unlinked:
não há vínculo B no dev, somente tentativa expirada sem evento de confirmação.
A preservada, total duas respostas/duas revisões, reprocessamento sem duplicação.
[Evidência](evidencias/T04_PROVA_B.md). O roteiro B abaixo foi parcialmente tentado,
não aprovado: não repetir envio nem associar retroativamente; conferir/concluir
vínculo e resolver conciliação P06. Day não iniciado, formulário intacto.

Atualização: 04/11/2026. A prova positiva A e sua deduplicação estão registradas
em [T04_PROVA_POSITIVA](evidencias/T04_PROVA_POSITIVA.md); não repetir sem mudança.
Esta rodada acrescentou testes locais e procedimento de prova, não novas respostas
Google. T04 permanece parcial, sem conclusão/ACEITO. T05 e cálculo 3FM fora do escopo.

## 1. Automatizáveis no ambiente descartável

Todos abaixo EXECUTADOS/PASSOU em Test/PostgreSQL 55433, com transporte Google
fictício identificado; não são prova do serviço Google.

| Cenário novo | Evidência verificável |
|---|---|
| Falha na segunda página com baseline persistido | Nova linha da página 1 é revertida; ID/ciphertext/revisão anterior, watermark e LastSyncAt intactos; LastError registrado |
| Recuperação e duas repetições | Novo host de teste, mesmos dados/vault; recuperação importa duas novas respostas em três páginas; repetições unchanged=3; três linhas/três revisões, sem perda/duplicação |
| Paginação explícita | Três requisições observadas: sem token, token1, token2; mesmo filtro e Form; timestamps iguais/ordem não presumida; sobreposição do mesmo ID/hash deduplicada |
| Paginação administrativa | limit=1 percorre três páginas, IDs distintos e cursor final nulo |
| Token cíclico | pagination_invalid em duas páginas; rollback sem watermark parcial |
| Cancelamento na segunda página | CancellationToken realmente cancelado, rollback; nova tentativa importa duas linhas e repetição mantém unchanged=2 |
| Dois importadores concorrentes | Contextos distintos serializados pelo lock do Form; um importa três linhas e outro lê unchanged=3; três revisões, sem duplicação |
| Conta divergente | B tem vínculo próprio confirmado no fluxo fictício; resposta Google B com e-mail/ID de A no texto associa só B; conta não vinculada fica pendente |
| Estrutura muda durante leitura | Snapshot inicial compatível e final diferente: rollback das linhas novas, quarentena, v1/ciphertext/revisão/watermark anteriores intactos |
| Nova versão | Mesmo Form com v2 rejeitado 409; novo Form v2 da mesma atividade preserva v1; mesmo responseId em Forms distintos não mistura versões; repetição sem nova revisão |
| Conteúdo antigo divergente | Guarda revisão cifrada sem substituir conteúdo atual; remove associação automática, mantém pendência; repetição não duplica revisão/auditoria nem recua watermark |
| HTTP e autorização | 429/503 limitados a quatro tentativas; 401/403 sem loop no transporte; invalid_grant exige ação humana; importador tenta refresh uma vez e trata segunda recusa |
| Day backend | Antes de 00:00 e a partir de 00:00 seguinte fora do dia; 00:00 e 23:59:59.999999 válidos mesmo importados depois; datas fictícias fixas, relógio inalterado |

Limites: o fake registra mas não aplica o filtro temporal; prova montagem consistente,
não a semântica do filtro no Google. O novo host é outra WebApplicationFactory no
mesmo processo, reutilizando vault em memória; não é prova de queda do processo,
restauração DPAPI ou reinício do computador. Queda abrupta de processo no meio da
transação ainda pode receber ensaio adicional; falha controlada, cancelamento,
novo host e dois leitores concorrentes foram comprovados no descartável.

## 2. Provas reais possíveis com a configuração autorizada

A configuração atual permite somente leitura autenticada do formulário existente.
Não há autorização nova para alterar publicação, coleta, escopos ou consentimento.

- Nesta rodada: reinício técnico necessário ao build e conferência de preservação
  por SQL somente leitura. Nenhuma chamada manual repetiu a prova positiva.
- Após a resposta humana de B: consultar/importar via backend e comparar A/B;
  repetir a nova resposta para deduplicação é um cenário novo, não refazer A.
- Com ao menos duas respostas reais: uma leitura diagnóstica com pageSize=1 pode
  comprovar múltiplas páginas Google. Deve usar o grant existente no backend,
  guardar tokens apenas em memória e registrar só contagens/igualdade dos IDs.
  A consulta normal do importador usa pageSize=100: duas respostas não comprovam
  duas páginas nesse caminho. Não mudar o worker nem criar 101 respostas artificiais.
  A sonda de pageSize=1 ainda precisa ser preparada quando houver volume suficiente.
- Nova versão/cópia registrada e acessível à mesma proprietária: leitura, snapshot
  e importação da cópia, sem mudar a versão 1. Depende da criação humana abaixo.

Sem novos envios ou cópias, há uma única resposta real. Não é possível provar
agora várias páginas não vazias, autoria B, edição ou fechamento Day a partir dela.
Falhas HTTP desta rodada foram injetadas localmente; não simular indisponibilidade
real removendo acesso/revogando grant. A prova real de recuperação após indisponibilidade
continua pendente; eventual ensaio futuro exige janela acordada e não requer revogação.

## 3. Um roteiro humano, em etapas

Interface local: [Reconexão dev](https://localhost:5173/).
Formulário v1: link de resposta da prova T04 registrado em `local-data/t04-identidades-teste.json` (não versionado).
Não enviar códigos, tokens, URLs OAuth, screenshots privadas ou conteúdo das respostas.

| Conta | Link / ação humana | Resultado esperado e ponto de parada |
|---|---|---|
| Local aluno.b@example.test; conta Google B prevista | Na interface, entrar como B, iniciar vínculo Google e conferir candidata antes de confirmar. Se houver vínculo ou candidata diferente, parar e informar, sem substituir | B vinculado por sua própria autorização. Não altera A nem proprietária |
| Google B; sessão local A em perfil/navegador/contexto independente, se mantida | Abrir o link v1 acima, conferir que o Google mostra B e enviar **UMA** resposta fictícia completa. Pode usar aluno.a@example.test em um campo textual para comprovar que o texto não escolhe autoria. Informar apenas envio concluído | Esperado total de duas respostas, original A intacta e nova exclusivamente B. Aguardar conferência do agente antes de novo envio |
| Proprietária de teste | Etapa posterior: criar cópia v2 e cópia negativa separadas, sem editar v1. Conferir VERIFIED, cinco obrigatórias e flags; informar IDs de edição e links de resposta | Cópias ainda não criadas nesta rodada. Cadastrar v2 da mesma atividade, manter original. Negativos de conta não vinculada/estrutura/edição somente na cópia destinada a isso |
| Proprietária; respondente A ou B | Criar cópia Day conforme procedimento abaixo e informar data D e links antes de programar a prova | Só a cópia muda disponibilidade. Não usar o formulário v1 como Day |

Não é necessário revogar a proprietária ou refazer OAuth A. Criação/confirmar vínculo
B é ação de Arthur; o agente não confirma por ele. Para negativo com conta sem
vínculo, propor primeiro a proprietária como respondente **na cópia negativa**,
sem vinculá-la a aluno. Isso acrescenta uma resposta fictícia nessa cópia; conferir
permissão de responder antes do envio. Esperado unlinked/autor nulo, nunca A/B.

### Day: procedimento antes de qualquer alteração Google

Impacto proposto: criar um Form de teste separado, com cinco perguntas fictícias
obrigatórias e VERIFIED; publicar somente para respondentes de teste; abrir/fechar
**essa cópia**, gerando apenas respostas fictícias de ensaio. Nenhuma alteração
na v1, vínculo ou consentimento existente. Não executar sem combinar data D e
conferir previamente o procedimento/disponibilidade com Arthur.

Janela exigida: `[D 00:00:00, D+1 00:00:00)` em America/Sao_Paulo. Em novembro de
2026 equivale a `[D 03:00:00Z, D+1 03:00:00Z)`. Escolher D futuro com presença
na abertura e fechamento; não alterar relógio, sistema ou timezone do computador.

Preparação pela proprietária: copiar/configurar com baseline zero, edição após envio
e resumo público desabilitados, limite de uma resposta desabilitado, A/B autorizados
e cinco perguntas obrigatórias com VERIFIED. Desabilitar limite por quantidade para
não confundir rejeição por uma resposta anterior com fechamento temporal.
Janelas do mesmo perfil compartilham cookies; usar contextos/perfis independentes.
Manter sem aceitar
respostas antes de D; verificar no Google **Publicado → Aceitando respostas →
Definir data de encerramento ou limite** e programar fechamento D+1 00:00 Brasília.
Conferir o fuso exibido; se não houver informação inequívoca, parar e validar a
conversão em cópia/ensaio separado, sem presumir que o Google usa Brasília.
A documentação comprova fechamento programável, não abertura automática nem
precisão de execução na fronteira; abertura manual às 00:00 deve registrar atraso.
Se não for possível abrir exatamente à fronteira, não declarar abertura exata aprovada.

| Momento real (Brasília) | Ação com link direto da cópia | Evidência/expectativa |
|---|---|---|
| D-1 23:59:30 | B abre link direto, inclusive sem navegar pelo Reconexão | Google fechado; não permite enviar |
| D 00:00:00 | Proprietária habilita aceitação; B abre/recarrega link e envia uma resposta fictícia | Registrar instante real da abertura e lastSubmittedTime; nenhum envio antes de D |
| D 23:58 | B abre outra aba do link e preenche sem enviar | Manter aba carregada para tentativa pós-fechamento |
| D 23:59:30 | A envia em outra aba | API deve registrar envio em D; pode importar em D+1 e manter elegibilidade |
| D+1 00:00:05 | B tenta enviar pela aba aberta antes da virada | Google deve negar; nenhuma nova resposta correspondente |
| D+1 00:00:10 | B abre link direto em aba nova e tenta acessar envio | Google fechado, sem envio permitido |

Registrar hora de observação e timestamps do Google, contagens antes/depois e
mensagens sanitizadas. Confirmação visual sozinha não comprova submissão/negação:
conferir respostas pela API, inclusive depois de uma segunda consulta reconciliada.
Evitar reenviar em caso de resultado ambíguo. Não guardar o conteúdo das respostas
em evidência. Um ensaio com fechamento em alguns minutos prepara a operação,
mas não substitui a virada real. Repetir com navegador em outro fuso é cenário
adicional, sem alterar o relógio da máquina.

Se Google aceitar pela aba antiga ou link direto fora de D, registrar falha C13;
importador outside_day é defesa adicional, não cumprimento de envio somente no dia.
Parar e levar a limitação ao cliente, sem trocar o requisito por bloquear pontos.

Fontes oficiais conferidas em 04/11/2026:
[controle de respostas/fechamento](https://support.google.com/docs/answer/139706?hl=en),
[disponibilidade do fechamento nativo](https://workspaceupdates.googleblog.com/2026/01/forms-stop-collecting-responses.html),
[paginação e filtro](https://developers.google.com/workspace/forms/api/reference/rest/v1/forms.responses/list).

## 4. P03–P06: perguntas objetivas e recomendações, sem decisão presumida

Histórico anterior a D27–D30. P04 está SUPERADA por D28 (30 dias de calendário,
não 720h). As linhas de identidade, operação e retomada abaixo não são a P06 vigente
(D30: respostas anteriores ao vínculo).

| Pendência de negócio | Pergunta para Arthur/cliente | Recomendação sujeita a aprovação |
|---|---|---|
| P03 | Enquanto o inicial não for concluído, bloquear quais conteúdos/rotas? Manter conta, vínculo Google, ajuda, compra/renovação e admin acessíveis? Relatos também ficam acessíveis? | Manter autenticação/conta/vínculo/ajuda/caminho comercial e admin fora do gate; bloquear apenas o conteúdo que o cliente indicar, no servidor |
| P04 (SUPERADA por D28) | O acompanhamento abre após 720 horas exatas do envio válido do inicial ou no mesmo horário/data após 30 dias de calendário em Brasília? | Usar 720h a partir do envio válido para fronteira objetiva, se aprovado; não contar do instante de importação |
| P05 | Por instrumento, aluno pode consultar respostas próprias, editar ou reenviar? Se reenviar, qual resposta é vigente? | Até aprovação manter edição desligada, sem histórico próprio liberado por suposição; preservar todas observações e exigir revisão para edições, sem transferir autoria |
| Identidade/troca de Google (histórico) | Troca/desvinculação de Google será permitida? Quem aprova e quais provas exige? Respostas anteriores ao vínculo podem ser conciliadas? | Uma conta Google por aluno/uma associação por conta; troca auditada com nova prova de posse, sem transferência automática de respostas antigas; conciliação manual com evidências |
| Operação/escala (histórico) | Quantos Forms/Days/proprietários e respostas por dia/pico? Qual atraso aceitável, quem mantém publicação e reautoriza? | Definir responsável e SLA antes de dimensionar; Form novo por versão, snapshot imutável, reconciliação completa periódica e pendências visíveis |
| Retomada/Day (histórico; não é a P06 vigente) | Retomada depende somente do rascunho Google? Se a prova externa falhar na janela Day, qual tratamento de negócio será aprovado? | Não prometer retenção de rascunho entre contas/dispositivos. Manter C13 bloqueado até prova; apresentar alternativa somente após medir a falha |

### Limitações técnicas comprovadas ou ainda não comprovadas

- Comprovado no código/testes: associação depende do e-mail verificado vindo da
  API e vínculo OIDC, não de texto digitado/sessão que abriu o Form. A resposta
  Forms não fornece o sub OIDC do respondente. A política local atual aceita Gmail;
  ampliar para domínios externos exige análise adicional, não só decisão comercial.
- Comprovado no contrato Google: paginação usa nextPageToken com Form/filtro
  inalterados. O importador usa transação única por ciclo e não salva cursor por
  página; recuperação reinicia o ciclo. Limites atuais: 1.000 páginas/ciclo,
  pageSize=100, releitura integral diária e sobreposição temporal de dois minutos.
  Não houve benchmark/carga real ou validação de múltiplas páginas Google nesta rodada.
- Snapshot compara início/fim; mudança transitória de VERIFIED para e-mail digitado
  e volta entre observações pode não ser detectada. Não há garantia de autoria
  histórica só pelo estado VERIFIED atual; P06 precisa controle operacional.
- Diferenças de precisão no mesmo milissegundo têm compatibilidade delimitada
  documentada na prova positiva; não provam ausência de edição não observada.
- Abertura automática, exatidão do fechamento e recusa da aba antiga no Day ainda
  não foram comprovadas na conta real. A leitura Forms não impõe essas restrições.
