# Decisões consolidadas e substituições

Fonte: ZIP de 18/10/2026 e respostas explícitas de Arthur nesta conversa, até 31/10/2026.
Não houve inspeção do repositório atual nem demonstração de implementação.
APROVADO abaixo significa decisão informada por Arthur; não presume ata separada do cliente.

| ID | Decisão atual | Substitui / observação |
|---|---|---|
| D01 | Compra inicial parcelável e renovação paga a cada dois anos | Não implementar débito recorrente automático sem aprovação |
| D02 | Acesso por dois anos desde a liberação/ativação, com mínimo de seis meses garantidos | Substitui acesso enquanto existir/vitalício; expiração não ocorre aos seis meses; garantia em encerramento é P02 |
| D03 | Marco inicial na ativação da conta | Não usar confirmação do pagamento como início do primeiro período de acesso |
| D04 | Pagar antes; ativação por convite; convite reemitível sem perder compra | Compra com e-mail já existente precisa de fluxo técnico |
| D05 | II libera aos 200 pontos, sem novo pagamento nem outros pré-requisitos específicos de progressão | Substitui RF-061/062/063 e RN-020/021/022 no que exigiam compra/atividades; inicial ainda é obrigatório na entrada |
| D06 | Reversão da compra inicial sem direitos independentes suspende I e II; histórico preservado | Manter distinção entre acesso e saldo |
| D07 | Liberação manual concede mesma duração e progressão, sem checkout | Não autoriza pontos manuais nem II sem pontos |
| D08 | Todos os questionários no Google Forms, inclusive 3FM e Day | Cadastro de atividade e resultados no Reconexão; edição de perguntas no Google |
| D09 | Conta Google verificada vinculada ao aluno; todas as respostas importadas | Não confiar em e-mail digitado ou retorno visual |
| D10 | Formulário respondido muda por nova versão; mesma atividade não pontua de novo | Preservar questões/alternativas e versão original de cada submissão |
| D11 | Novos formulários comuns: 10 pontos por conclusão, uma vez por aluno/atividade | Não deixar valor dos pontos editável pelo admin sem nova aprovação |
| D12 | Day: cinco perguntas variáveis por dia; somente no dia em Brasília; sem bloqueio por ausência | Proposta anterior de Day atrasado bloquear não vigora |
| D13 | Inicial obrigatório na entrada; acompanhamento 30 dias após inicial | Escopo exato das rotas bloqueadas ainda pendente |
| D14 | 3FM: perguntas editáveis no Forms; resultados dentro do Reconexão; configuração de vínculos e parâmetros da fórmula oficial | Substitui exclusão total do editor em RF-049; não é editor de fórmulas livres; material ainda será enviado |
| D15 | Arthur inclui configuração parametrizada do 3FM no orçamento e prazo atuais | Não inventar detalhes de cálculo para cumprir prazo |
| D16 | Todos os administradores consultam relatos, respostas e resultados | Day privado em relação a outros alunos, não oculto dos admins pela decisão atual |
| D17 | Upload de vídeos pelo painel Reconexão | Arquivos enviados ao fornecedor, ainda não escolhido |
| D18 | Vídeo concluído +10 pontos aos 40% de trechos válidos únicos | Substitui 90% em requisitos, regras, arquitetura e aceite antigos |
| D19 | Admin distribui alunos nas turmas; limite de vagas | Substitui proposta de autoinscrição do aluno; cancelamento/realocação pendentes |
| D20 | Novo login encerra sessão anterior | Verificação no servidor nas requisições subsequentes |
| D21 | Saldo próprio/barra na Home; ranking só admin | Não divulgar dados de outros alunos |
| D22 | Relatos de até 1.000 caracteres, sem pontos, histórico do aluno ou resposta admin | Admin vê autor, texto e data/hora |
| D23 | Fornecedores não escolhidos; retenção precisa de orientação | Não tratar sugestões anteriores como contratação |

| D24 | Avisos por e-mail e na plataforma 60 dias antes e no vencimento | Não adicionar outros prazos como requisito aprovado |
| D25 | Vencimento bloqueia conteúdos; renovação confirmada concede mais dois anos | Preservar pontos, respostas, resultados e histórico; acesso ao caminho de renovação permanece |
| D26 | Preço de renovação configurável pelo admin e informado antes do pagamento | Registrar valor do pedido; política de mudança de preço em checkout aberto é P20 |

| D27 | Reconexão Day: 12 perguntas; prazo móvel de 30 dias; vencido o prazo sem conclusão válida, a navegação é bloqueada; conclusão válida concede 10 pontos, sem duplicar por repetição ou edição | Instrução de Arthur em 20/11/2026, adotando a versão do protótipo V2/V3 (REV2-06 a REV2-09). **Substitui D12** e a parte de D13 sobre o acompanhamento. Detalhes ainda abertos em P23 |
| D28 | 3FM obrigatório no primeiro acesso | Instrução de Arthur em 20/11/2026 (protótipo REV2-04). **Substitui** o gate de entrada pelo instrumento "Inicial" de D13. Instrumentos Inicial/Acompanhamento da T04 local não são descartados; sua pontuação fica pendente de reconciliação (P24) |
| D29 | Referência visual = CSS/HTML efetivamente aprovados no protótipo (azul-marinho `#082e56`, fundo `#061e32`, verde-petróleo `#246e6b`, verde-folha `#578b67`, DM Sans/Georgia, logotipo) | Descrição textual "azul-escuro e preto" diverge do CSS; prevalece o protótipo até nova decisão (instrução de Arthur, 20/11/2026) |
| D30 | T05 exibe saldo e barra até 200; a liberação definitiva do II não é aplicada só pelos 200 pontos até conferir todos os critérios vigentes; não haverá pagamento adicional pelo II | Instrução de Arthur em 20/11/2026; não altera D05, apenas posterga sua aplicação no servidor |

Arquitetura ASP.NET Core/.NET 10, React/TypeScript/Vite, PostgreSQL e identidade
propostos no ADR-0001 foram aprovados explicitamente por Arthur em 31/10/2026 nesta
sessão, com ajuste obrigatório: banco local por Docker Compose no Docker Desktop,
substituindo distribuição nativa/manual. Imagem fixada 18.6-bookworm e digest no ADR;
volume persistente dev, testes separados descartáveis, porta só loopback e segredos
fora do Git. P01 resolvida para a base; patches de pacotes e validação funcional na T01.
Essa aprovação não resolve P02–P22, não aprova fornecedores e não inicia T01 nesta resposta.
Prevalência: nova instrução explícita registrada > decisões atuais > requisito consolidado;
conflitos novos devem ser relatados. Material do cliente será referência literal dos cálculos,
não autorização implícita para mudar acesso ou pontuação.
