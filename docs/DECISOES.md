# Decisões consolidadas e substituições

Fonte: ZIP de 18/10/2026 e respostas explícitas de Arthur nesta conversa, até 31/10/2026.

Atualização de autoridade em 05/11/2026: Arthur aprovou P03–P06 nos termos D27–D30
abaixo. Essas decisões substituem expressamente propostas conflitantes anteriores,
inclusive 720h, gate indefinido e conciliação administrativa retroativa nesta entrega.
Decisão de negócio aprovada não significa implementação, validação ou aceite T04.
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
| D13 | Inicial obrigatório na entrada; acompanhamento 30 dias após inicial | Detalhado/substituído por D27/D28 quanto ao gate e contagem de calendário |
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
| D27 | P03: antes do inicial, permitir conta, vínculo Google, questionário inicial, ajuda, logout e regularização de acesso; bloquear demais funcionalidades do aluno; admin mantém permissões | Substitui gate pendente/propostas que mantinham relatos ou outros conteúdos acessíveis antes do inicial; autorização de perfil continua válida |
| D28 | P04: liberar acompanhamento após 30 dias de calendário em America/Sao_Paulo, desde envio válido do inicial, preservando horário local | Não usar 720 horas como definição. Bloqueio por atraso e recorrência posterior não aprovados; permanecem isolados em P23 |
| D29 | P05: nesta versão, aluno sem consulta própria ou edição; uma conclusão válida por atividade; acompanhamentos são atividades distintas; respostas extras preservadas sem substituir automaticamente a válida ou gerar benefício duplicado | Substitui propostas de histórico/edição/reenvio com substituição automática; não implementa pontos T05 ou gera recorrência |
| D30 | P06: respostas anteriores ao vínculo ficam pendentes e consultáveis pelo admin; sem conciliação retroativa nesta entrega; vínculo deve preceder novo envio elegível | Substitui proposta de conciliação administrativa explícita desta T04, ainda que tecnicamente viável. B antiga permanece sem associação; preserva histórico/importações |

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

## D31 — Metodologia 3FM aprovada em 13/12/2026
Arthur aprovou o modelo de cálculo normalizado, pesos iniciais iguais, escala 0–4, cinco faixas, textos-base, arredondamento, empates, relatório e configuração versionada descritos em [T10_3FM_ESPECIFICACAO](T10_3FM_ESPECIFICACAO.md). D31 prevalece sobre a espera pela fórmula externa em D14/D15, R33 e P08 no escopo explicitado. Arthur solicitará ao cliente as 40 perguntas e alternativas; a coordenação preparará a matriz e vetores finais. Não equivale a aceite C23/C24 ou confirmação independente do cliente. Preservar D27–D30 e os 10 pontos únicos.

## D32 — Gerenciador nativo autorizado em 13/12/2026

Arthur autorizou expressamente a missão integral do gerenciador nativo. Substitui D08 e D14, R14/R20 e trechos antigos de escopo/arquitetura que exigiam criação e preenchimento exclusivamente no Google. Admin edita conteúdo nativo; sistema protege categorias, gate, disponibilidade, versionamento, cálculo e pontos. Google permanece preservado durante coexistência, com identidade verificada para sua própria origem. D09/D30 não se aplicam como requisito de vínculo Google a envios nativos autenticados. D10/D11/D12/D16/D27–D29/D31 e demais regras de negócio permanecem. Rascunho próprio nativo e resultado próprio 3FM são autorizados; respostas brutas definitivas continuam restritas à administração, sem mudança nos relatos. A missão pede resultado geral e infraestrutura por pilar; a matriz/agregação oficial e vetores finais continuam sujeitos à homologação, sem inventar instrumento oficial. Ver [especificação consolidada](FORMULARIOS_NATIVOS.md).

## D33 — retirada da integração externa de formulários (14/12/2026)

Arthur determinou nesta conversa: “remova tudo referente ao google forms, ele não é necessário”. Substitui a coexistência operacional prevista em D32 e as exigências remanescentes D08/D09/D14 sobre fornecedor/vínculo. Formulários são exclusivamente nativos; retirar OAuth/vínculo dedicado, transporte/API externa, importador, worker, menus, redirecionamentos e comandos de configuração/reparo. Nenhuma chamada, credencial ou autorização externa é necessária para operar os questionários. Manter somente os dados e migrações históricos para preservar respostas, conclusões e pontos já registrados; não revogar consentimentos nem apagar dados sem ordem específica. Google Meet como link de reunião pertence a outra função e permanece. D27/D28/D29/D31, privacidade, catálogo, vigência e ledger mantêm suas regras. Evidências anteriores permanecem históricas.
