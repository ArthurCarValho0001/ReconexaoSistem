# Pendências por impacto

## Consolidado em 14/12/2026 — o que falta para concluir o Reconexão I e II

Situação: os formulários nativos (PRs #13 e #14) estão na main `c041c28`, VALIDADO_LOCAL e sem aceite formal. O PR #12 foi encerrado sem merge, como substituído. O Google Forms foi retirado (D33) e as pendências que dependiam dele deixam de existir; o Google Meet como link de reunião continua. [Evidência da homologação](evidencias/HOMOLOGACAO_FORMULARIOS_NATIVOS_2026_12_14.md) · [roteiro de testes](ROTEIRO_TESTE_FORMULARIOS_NATIVOS.md).

### A. Pendências técnicas (não dependem de decisão; executáveis pela equipe)

| # | Pendência | Critério | Observação |
|---|---|---|---|
| T1 | Proteger módulo/aula com histórico contra exclusão ou alteração que quebre conclusões e pontos | C20 | Hoje a preservação de fatos e ledger está comprovada; falta a proteção explícita do módulo |
| T2 | Retestar vencimento do acesso e links já emitidos (material, vídeo, reunião) | C30 | Vigência no servidor já existe |
| T3 | Ensaio de restauração em outro cluster/máquina | C28 | Restauração no próprio Test já passou em 10/12 |
| T4 | Medir carga dos envios de formulários (lock global serializa gravações) e do catálogo | C29/P16 | Metas dependem de P16; a medição de linha de base pode ser feita já |
| T5 | Integração contínua (build + testes) e proteção da branch main | — | O repositório não tem CI e a main está sem proteção |
| T6 | Revisão de acessibilidade (teclado, leitor de tela, contraste) dos fluxos de aluno e admin | C29 | Parcialmente verificado |
| T7 | Adequar a interface à referência visual e comparar desktop/celular | C29/P18 | Depende da confirmação do snapshot de referência (P18) |
| T8 | Pipeline de publicação, ambiente de homologação hospedado, backups e monitoramento | C27/C28 | Depende do fornecedor de hospedagem/banco (P10) e de autorização de deploy |
| T9 | Adaptadores reais de e-mail, gateway e vídeo, após a escolha do fornecedor | C01–C03, C18, C19, C22, C31 | O código de domínio e a fila existem; faltam os conectores |
| T10 | Configurar os instrumentos oficiais no editor (inicial, acompanhamentos, Days, exercícios, 3FM) e validar os vetores 3FM | C23/C24 | Trabalho técnico curto, que só pode começar após receber o conteúdo (P08) |

### B. Decisões que dependem de Arthur ou do cliente

| # | Decisão | Bloqueia |
|---|---|---|
| P08 | Enviar as 40 perguntas/alternativas oficiais do 3FM e validar matriz, agregação, devolutivas e vetores | Publicação do 3FM real, aceite C23/C24 |
| — | Enviar o conteúdo oficial do questionário inicial, acompanhamento, Days e exercícios | Uso real dos formulários |
| P09 | Gateway de pagamento, meios, vínculo com conta existente, estorno parcial | C01–C03, venda real |
| P10/P12 | Fornecedores de vídeo, e-mail, hospedagem e banco; região; limites de upload | C18/C19/C22/C27/C31, produção |
| P07 | Regras do player (velocidade, vários dispositivos, interrupções) para o crédito de vídeo | C18/C19 |
| P19–P21 | Renovação (datas antecipada/tardia/29-02), validade do preço, estorno de renovação | C32/C33 |
| P22 | Rotas permitidas ao aluno vencido e tratamento de avisos atrasados | C30 e gate final |
| P11 | Retenção e exclusão de relatos, respostas, logs e backups | Produção com dados reais |
| P13 | Turmas: múltiplas turmas, realocação, cancelamento | Operações de turma |
| P14 | Campos de oferta e descontos | Administração comercial |
| P15 | Período e desempate do ranking; definição de presença/evasão | Indicadores |
| P16 | Navegadores suportados, carga, perda admissível e tempo de recuperação | Aceite não funcional (T4) |
| P17 | Responsável e identidade do primeiro administrador real | Primeiro uso real |
| P18 | Confirmar o snapshot visual de referência | T7 |
| P02 | Garantia mínima se a plataforma encerrar; continuidade da comunidade | Produção/venda |
| P23/P24 | Recorrência/atraso do acompanhamento; horários inexistentes em mudança de fuso | Somente esses comportamentos futuros |
| Aceite | Aceite formal dos critérios validados localmente e autorização de deploy em produção | Entrega ao cliente |

Pendências históricas que deixaram de existir com D33: provas reais com novos envios no Google Forms (C10/C12/C13/C15 pelo provedor), autorização da proprietária Google, vínculo de identidade Google e conciliação de respostas anteriores ao vínculo (P06 aplicada apenas ao histórico arquivado).

D33 — ordem posterior de Arthur: retirar integralmente a operação Google Forms e OAuth dedicado. Plataforma exclusivamente nativa; tabelas/migrações/evidências anteriores são arquivo histórico, não integração ativa. Esta decisão substitui orientações de coexistência/pausa/sync abaixo. Remoção IMPLEMENTADA/VALIDADO_LOCAL em14/12: backend175/175, regressão navegador44/44, nativos reais6/6, controles30/54/10; builds e schema/histórico preservados. [Evidência D33](evidencias/RETIRADA_FORMS_D33.md).

## Decisões para homologação e operação

As recomendações abaixo aguardam decisão de Arthur e do cliente. P01 e P03–P06 já têm decisão para o escopo registrado. A coluna de impacto indica onde uma escolha altera o produto.

| Pendência | Escolha e impacto | Recomendação técnica |
|---|---|---|
| P02 | Encerramento da plataforma antes da garantia mínima e continuidade da comunidade. A escolha define o atendimento aos compradores. | Registrar o procedimento de continuidade antes da venda. |
| P07 | Velocidade do player, múltiplos dispositivos e tolerância a interrupções alteram o crédito de trechos assistidos. | Aprovar exemplos de sessões e interrupções antes de ajustar a telemetria. |
| P08 | Parcialmente resolvida por D31: fórmula, faixas, empates, arredondamento e textos-base aprovados por Arthur. | Receber perguntas/alternativas e preparar matriz, agregação, devolutivas específicas e vetores finais conforme [T10_3FM_ESPECIFICACAO](T10_3FM_ESPECIFICACAO.md). |
| P09 | Gateway, meios de pagamento, vínculo a conta existente e estorno parcial alteram checkout, concessão e reversão. Conciliação automática exige prova de titularidade; análise administrativa exige um fluxo de atendimento. | Validar o contrato em sandbox e definir a prova de titularidade. Manter a indicação de revisão até aprovação. |
| P10 e P12 | Fornecedores, região de armazenamento e limites de upload afetam custo, latência e distribuição privada. | Comparar propostas com um PDF e um vídeo representativos. Manter o limite local fora das condições comerciais. |
| P11 | Prazos de retenção e pedidos de exclusão alteram relatos, respostas, logs e backups. | Aprovar prazos por categoria e como atender exclusões após restauração. |
| P13 | Turma única ou múltiplas turmas e regras de realocação alteram vagas e histórico. | Aprovar exemplos de troca, cancelamento e lotação antes de liberar essas operações. |
| P14 | Campos de oferta e validade de descontos determinam o preço exibido e cobrado. | Preservar a oferta registrada em cada pedido e aprovar quais campos podem mudar para pedidos futuros. |
| P15 | Período e desempate mudam o ranking. Clique, presença e evasão medem comportamentos diferentes. | Aprovar exemplos de empate e indicar a fonte de comprovação de presença antes de exibir esse indicador. |
| P16 | Navegadores suportados, carga e tempos aceitáveis de recuperação definem os testes não funcionais. | Fixar cenários de carga, perda admissível de dados e prazo de recuperação antes do ensaio de produção. |
| P17 | A identidade e o responsável pelo primeiro administrador determinam o acesso inicial real. | Nomear o responsável e usar o bootstrap controlado existente. |
| P18 | A revisão visual a homologar determina quais diferenças são defeitos. | Identificar o commit ou snapshot aprovado e comparar as mesmas telas em desktop e celular. |
| P19 | Renovar a partir do vencimento ou do pagamento produz datas diferentes. Fuso e 29/02 também alteram a fronteira. | Aprovar datas esperadas para renovação antecipada, tardia e bissexta antes de gerar a nova vigência. |
| P20 | Honrar o preço ao abrir checkout ou exigir nova oferta após alteração muda o valor a pagar. | Aprovar validade da oferta e nova confirmação quando o valor mudar. |
| P21 | Reversão de renovação com concessões simultâneas altera quais períodos continuam ativos. | Definir o efeito por origem do direito e testar sobreposição com concessão manual. |
| P22 | Rotas permitidas ao vencido e tratamento de avisos atrasados afetam regularização e mensagens recebidas. | Aprovar uma lista de rotas e exemplos de falha que atravessam a data do vencimento. |
| P23 | Recorrência do acompanhamento e bloqueio por atraso ampliariam o gate. | Manter o comportamento já aprovado enquanto o cliente avalia essa ampliação. |
| P24 | Horário civil inexistente ou ambíguo admite diferentes instantes ou nenhum. | Aprovar exemplos com o instante esperado antes de escolher deslocamento ou offset. |

**Autoridade vigente: D27–D30, aprovadas em 05/11/2026.** P03/P04/P05 e a política
de respostas anteriores ao vínculo de P06 estão decididas no escopo T04. As notas
datadas abaixo sobre 720h, gate indefinido e conciliação em discussão são histórico
superado, não bloqueios ou regras atuais. Implementação/validação são estados separados.

Histórico da consolidação anterior às D27–D30: positivas A/B e paginação real comprovadas,
sem aceite integral. [Perguntas mínimas versus adiáveis](T04_CRITERIOS_CONSOLIDADOS.md).
P03/P04 bloqueiam C15; P05 bloqueia direitos de edição/histórico não aprovados;
P06 precisa delimitar pendência controlada versus conciliação obrigatória, mas
não impede testes independentes sem mudança de regra. Proposta de conciliação
do usuário segue SEM APROVAÇÃO/IMPLEMENTAÇÃO. B antiga permanece pendente.
Day requer cópia/data e participação humana, não decisão para autorizar atraso.

Histórico T04, 04/11 (superado): P03–P06 continuavam abertas. Perguntas objetivas,
recomendações sujeitas a aprovação e limitações técnicas separadas em
[T04_CENARIOS_RESTANTES](T04_CENARIOS_RESTANTES.md). Positiva A real aprovada
parcialmente e 20 novos casos locais/duas regressões passaram, sem resolver gate,
prazo, política de edição ou conciliação retroativa por suposição.

Nada abaixo impede leitura, organização ou planejamento local. Bloqueie apenas a
implementação/aceite indicado. Responsável por negócio: Arthur/cliente; por técnica: Codex
propõe e Arthur decide. Não marcar pendência resolvida só porque existe um mock.

| ID | Pergunta / decisão | Bloqueia | Ação |
|---|---|---|---|
| P01 | Base técnica e método de banco local | RESOLVIDA para início T01 | Arthur aprovou em 31/10/2026 com Docker Compose; imagem 18.6-bookworm/digest no ADR; patches de pacotes e testes funcionais ficam na T01 |
| P02 | Como cumprir mínimo garantido se plataforma encerrar antes? Comunidade acompanha novo acesso? | Encerramento/produção | Definir processo, sem criar expiração aos seis meses |
| P03 | RESOLVIDA por D27: conta/vínculo/inicial/ajuda/logout/regularização antes do inicial; demais funções aluno bloqueadas, admin mantém permissões | Não é mais decisão bloqueadora | Implementar/testar gate no servidor; não liberar relatos antes do inicial |
| P04 | RESOLVIDA por D28: 30 dias de calendário America/Sao_Paulo desde envio válido, horário local preservado; não 720h | Não é mais decisão bloqueadora da contagem | Implementar/testar fronteira; atraso/recorrência separados em P23 |
| P05 | RESOLVIDA nesta versão por D29: sem consulta própria/edição, conclusão única por atividade, extras preservadas sem substituição/benefício duplicado | Não habilitar direitos fora da decisão | Implementar conclusão única sem pontos; acompanhamentos explicitamente distintos |
| P06 | RESOLVIDA nesta entrega por D30: anteriores ao vínculo pendentes/admin, sem conciliação retroativa | Não bloqueia integração aprovada; conciliação excluída | Preservar B antiga sem associação; retomada/escala e eventual troca geral continuam limites/escopo futuro, não autorização implícita |
| P07 | Reprodução acelerada, reconciliação entre dispositivos, tolerância de telemetria | T09 player | Definir política proporcional e limitações |
| P08 | Metodologia aprovada por D31; instrumento e matriz final pendentes | Publicação real e aceite T10 | Motor genérico/editor podem avançar com fixtures sintéticas; Arthur solicita perguntas/alternativas |
| P09 | Provedor checkout e meios habilitados; conta já existente; renovação; estorno parcial | T07 real | Escolher/verificar sandbox; não transformar em assinatura |
| P10 | Vídeo, e-mail, hospedagem e banco gerenciado | Integrações/publicação | Comparativo existe, nenhum contratado |
| P11 | Retenção de relatos/respostas/logs/backups e pedidos de exclusão | Produção com dados reais | Proposta operacional e avaliação do cliente |
| P12 | Limites de arquivos e upload; materiais protegidos; CDN/região | T08/T09 reais | Dimensionar com serviço aprovado |
| P13 | Realocação/cancelamento de turmas; pode alocar em mais de uma? | Operações correspondentes de T06 | Não criar fila ou autoinscrição |
| P14 | Campos de ofertas/descontos e impacto não retroativo | Administração comercial | Detalhar sem cupons |
| P15 | Período/empate do ranking; significado de evasão e presença | Métricas correspondentes | Não usar clique como presença comprovada |
| P16 | Navegadores, pico de carga, retenção/recuperação e alertas | Aceite não funcional/produção | Propor metas mensuráveis antes de prometer |
| P17 | Quem é primeiro admin e como criar com segurança | Primeiro uso real | Bootstrap controlado; sem senha fixa em seed |
| P18 | Versão visual atual do protótipo | Fidelidade visual | Obter snapshot/commit, não presumir merge anterior |

| P19 | Renovação antecipada conta do vencimento e tardia da reativação? Dois anos de calendário, fuso/horário e caso 29/02? | Cálculo definitivo de vigência | Recomendações ainda não confirmadas; decidir e testar fronteiras |
| P20 | Alteração do preço pelo admin afeta checkout de renovação já iniciado? | Checkout de renovação | Definir validade da oferta e registrar preço do pedido |
| P21 | Estorno de renovação, direitos sobrepostos e concessão manual coexistente | Reversões de renovação | Não revogar acesso independente por suposição |
| P22 | Rotas permitidas ao vencido e tratamento de avisos falhos/atrasados | Gate final e operação dos avisos | Manter caminho de renovação; definir processamento, reconciliação e alerta |
| P23 | Bloqueio por atraso e recorrência posterior do acompanhamento NÃO aprovados | Somente esses comportamentos futuros | Não impor expiração por atraso nem gerar acompanhamentos recorrentes; não bloquear gate/prazo já aprovados |
| P24 | Destino local de calendário inválido/ambíguo em eventual transição de fuso | Somente casos excepcionais sem instante único | Não inventar deslocamento de horário/offset; sinalizar resolução necessária; dias válidos avançam normalmente |

## Registro de resolução

### P18 — referência reiterada em 02/11/2026 (parcial)

Arthur indicou expressamente https://arthurcarvalho0001.github.io/Reconexao/ como
referência de fidelidade. [Registro da fonte](REFERENCIA_VISUAL.md): main público
`1379295152281a4d2793036c84e8018d3a84d5ac`, sem prova do deploy correspondente ou
comparação renderizada. A interface provisória da aplicação diverge de shell,
paleta, marca e componentes. P18 não encerrada; não importar regras antigas do
protótipo. Adequação e revisão visual desktop/mobile continuam necessárias.

### Autorização Google da proprietária em Dev — encerrada em 13/12/2026

A autorização expirada desde 15/11 foi renovada por Arthur no navegador. Os três
formulários sincronizaram sem erro e sem perda ou duplicação de respostas,
revisões, conclusões ou pontos. Provas C10, C12, C13 e C15 com novos envios
continuam pendentes. [Evidência](evidencias/REAUTORIZACAO_GOOGLE_2026_12_13.md).

### Implementação local T04 — 02/11/2026 (sem resolução de negócio)

Arthur confirmou recriação/invalidação dos clientes OAuth e as configurações manuais
do Form de teste, inclusive nenhuma resposta enviada. JSONs/projeto/callbacks/ignore
conferidos localmente; autorização Google e baseline pela API ainda pendentes de
ação no navegador. Código/testes locais não resolvem P03–P06. Política conservadora
mantém respostas anteriores ao cadastro/vínculo e edições pendentes; não é decisão
definitiva de associação retroativa. C13 precisa prova real da janela no Google;
C15 depende P03/P04. Evidência em [T04_IMPLEMENTACAO](evidencias/T04_IMPLEMENTACAO.md).

### Preparação T04 — 01/11/2026 (sem resolução de negócio)

P03–P06 permanecem abertas. Perguntas delimitadas, efeito no aceite e plano de prova
constam de [T04_FORMS_PROVA](T04_FORMS_PROVA.md). Incluem rotas anteriores ao inicial,
30 dias/720 horas, consulta/edição/reenvio, troca de vínculo, associação atrasada,
volume de Forms e responsabilidade operacional. A API não retorna `sub` do aluno;
coleta VERIFIED e OIDC são provas diferentes. Fechamento nativo Google por data/hora
é candidato a testar, não prova já realizada de C13. Preparação não resolve P06 nem
autoriza regras de associação retroativa. Sem integração real ou implementação T05.

### Triagem T00 — 31/10/2026

Nenhuma decisão de negócio foi resolvida nesta etapa. Dependências por módulo:

| Módulo/entrega | Pendências e fronteira bloqueada | Trabalho independente possível após P01/T01 |
|---|---|---|
| Fundação T01 | P01 resolvida; PostgreSQL em Compose ainda não criado/executado | Base aprovada; T01 não iniciada por instrução explícita |
| Identidade T02 e entrada T04 | P03 gate; P17 primeiro admin real | Login/sessão/revogação e bootstrap com conta fictícia |
| Relatos T03 | P03 gate final, P11 retenção real | Envio e consulta admin sem exclusão automática |
| Forms/Day T04/T05 | P03/P04/P05/P06; configuração Google e prova real | Contratos/fixtures identificadas, importação e ledger locais sem alegar integração |
| Conteúdo/vídeo T06/T09 | P07 telemetria, P10/P12 fornecedor e limites | Catálogo e políticas de acesso; player final depende de prova real |
| Turmas T06 | P13 realocação/cancelamento/múltiplas turmas | Alocação admin com capacidade transacional |
| Comercial/acesso T07 | P09/P14, P19–P21 vigência/preço/reversões, P22 gate vencido | Modelar contratos sem escolher regras ou fornecedor |
| E-mail/materiais T08 | P10/P12 e P22 operação dos avisos | Fila persistente e adapter local explícito |
| 3FM T10 | P08 instrumento/matriz/vetores finais; retomada Google (limite operacional) | Motor e editor conforme D31; publicação real e aceite pendentes |
| Painéis/UX T11 | P05 consulta própria, P15 métricas, P18 protótipo | Métricas aprovadas e saldo individual |
| Homologação/produção T12/T13 | P02/P11/P16 e integrações reais; autorização de publicação | Plano de testes, restauração e handover |

P19 também afeta a fronteira de calendário do primeiro período de dois anos;
P22 não autoriza negar o caminho de renovação. Decisões pendentes devem gerar
cenários BLOQUEADOS específicos, sem dar aceite integral ao módulo por fixtures.

Resolução P01, 31/10/2026, Arthur: base técnica aprovada com PostgreSQL em Docker
Compose no Docker Desktop existente, substituindo método nativo. Afeta ADR-0001,
arquitetura e execução local; desenvolvimento persistente e testes descartáveis isolados,
loopback e segredos fora do Git. Sem mudança de regra de negócio ou teste funcional
alegadamente concluído. Docker e manifesto verificados; não iniciar T01 nesta resposta.

Ao resolver: data, pergunta, resposta literal resumida, responsável, requisitos afetados,
efeito em teste/dados/integração e decisão substituída. Atualizar `DECISOES.md` e critérios.
Não reabrir preço/prazo/pagamento como pré-condição de uma tarefa técnica independente.

### Execução independente T03 — 01/11/2026

P03 (gate inicial) e P11 (retenção/produção com dados reais) continuam pendentes.
T03 implementa envio autenticado e consulta administrativa conforme D16/D22, sem
gate inicial, exclusão automática ou prazo de retenção inventados. Essa execução
local não resolve essas pendências nem autoriza produção com dados reais.

### P08 — decisão parcial em 13/12/2026
Arthur aprovou a metodologia D31 e autorizou sua publicação documental. Aguardam-se as 40 perguntas e alternativas; coordenação prepara matriz, agregação, devolutivas específicas e vetores finais. C23/C24 continuam sem aceite. Ver [especificação](T10_3FM_ESPECIFICACAO.md).

## D32 — pendências preservadas

A missão de 13/12 autoriza editor e preenchimento nativos, substituindo a obrigação operacional Google de novos formulários. A espera pelo conteúdo oficial não bloqueia motor/editor 3FM. Continuam pendentes instrumento oficial, matriz semântica e agregação definitiva, vetores finais e homologação C23/C24. A normalização de conjunto geral e itens de pilar atende à infraestrutura solicitada, sem afirmar homologação metodológica final. Retenção/exclusão de dados pessoais continua pendente. Integração com PR #12 deve reconciliar migrations/checks/contratos antes de merge. Desativação definitiva Google aguarda conferência de histórico e homologação; nenhuma revogação/exclusão autorizada.
