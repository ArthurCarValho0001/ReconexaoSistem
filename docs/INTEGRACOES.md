# Integrações: estratégia e fronteiras

## Google Forms (aprovado como abordagem, ainda não homologado)

Autoridade posterior 05/11: D27–D30 resolvem o escopo P03–P06 nesta versão,
inclusive calendário e exclusão de conciliação retroativa; implementação local
em [execução P03–P06](T04_P03_P06_EXECUCAO.md). Não usar propostas720h ou
conciliação antiga como regra. Day/versões reais continuam provas separadas.

Estado atual em 04/11: [positiva A real/dedup](evidencias/T04_PROVA_POSITIVA.md)
passou no escopo delimitado. Continuação de resiliência/páginas/identidade/versões
passou localmente, com dev preservado; não é nova prova Google.
[Evidência](evidencias/T04_RESILIENCIA_VERSOES.md) e
[roteiro restante/Day/P03–P06](T04_CENARIOS_RESTANTES.md). T04 integral pendente.
Os parágrafos datados abaixo são histórico, superado pelos resultados atuais.

Implementação local em 02/11/2026: [arquitetura e execução reais](T04_FORMS_EXECUCAO.md).
OAuth aluno/proprietária separados, correlação Lax sem alterar sessão Strict,
vault DPAPI Windows, worker/paginação/reconciliação e consultas admin implementados.
Testes locais passaram; nenhuma autorização/importação Google real comprovada ainda.
Cliente/flags manuais confirmados por Arthur, baseline API e consentimento navegador
pendentes. Transação integral de varredura substitui cursor durável incremental da
proposta inicial. Estruturas simples somente; P03–P06/C13/C15 continuam abertas.

Histórico da preparação T04 em 01/11/2026: [plano, configuração, cotas e prova real](T04_FORMS_PROVA.md).
Recomenda-se provar consulta autenticada Forms API e reconciliação em localhost,
com consentimento da proprietária separado do OIDC do aluno. Nada implementado ou
validado no Google nesta execução. Forms retorna `respondentEmail`, sem `sub`;
associação exige coleta VERIFIED comprovada e vínculo verificado, com quarentena
de ambiguidade/mudança. P03–P06 continuam abertas.

Há fechamento nativo por data/hora no Google desde janeiro de 2026, candidato à
prova do Day: [anúncio oficial](https://workspaceupdates.googleblog.com/2026/01/forms-stop-collecting-responses.html).
Não comprova abertura agendada nem elimina teste de fuso, virada e aba já aberta.
O plano não autoriza script/endpoint público, mudança de conta ou contratação.

O admin edita perguntas no Google; a plataforma cadastra atividade e versão. Ela importa
todas as respostas, associa aluno pela identidade Google verificada e registra conclusão
e pontos só após validação de servidor. Voltar à página ou um iframe carregar não é prova.

T04 compara Apps Script com gatilho e comunicação autenticada versus leitura autenticada
da API com consulta/reconciliação. Não configurar um gatilho/projeto por formulário
indefinidamente: verificar cotas, número de formulários/dias e operação da conta proprietária.
O cadastro de um formulário novo deve ter onboarding claro e estado de integração validado.

Proposta de webhook: segredo somente servidor/script, assinatura da mensagem e controle
de repetição, com ID externo único, timestamp e esquema validado. Uma URL secreta sem
validação não basta. Um ID preenchido no Forms não autentica aluno. E-mail coletado
precisa ser verificado, não resposta textual. Nunca enviar access token ao frontend.

Separar data de submissão, chegada e processamento. Retry/reconciliação devem recuperar
envio após falha de rede sem duplicar pontos. Atualização de respostas deve preservar
versões; limitar edição no Google não substitui validação do servidor. Item alterado na
estrutura exige nova versão e nova validação de configuração.

Para desenvolver localmente, uma fixture autenticada de teste valida domínio, mas não a
integração. Para prova real usar conta de teste, formulário sem dados pessoais reais e
HTTPS alcançável para callback OU consulta API sem callback; escolher após avaliação.
Retomada do Google, múltiplos logins, e-mail diferente e formulário despublicado são testes.
Day exige prova antes/depois da data de Brasília também pelo link direto do Google.
Rejeitar pontos fora do dia é necessário, mas não prova impedimento do envio. Se a
capacidade Google não atender R19, bloquear esse aceite e pedir decisão de Arthur.

## Pagamentos

Um checkout externo a escolher, compra única parcelável, confirmação confiável, ativação
e reversão. Adapter fake local não libera compras reais. Não escolher assinatura para
representar parcelamento. Consultar estado confiável, conferir valor/moeda/pedido,
guardar idempotência e processar notificações fora de ordem. Estorno parcial é pendência.

## Vídeos e e-mail

Admin envia vídeo pelo Reconexão ao fornecedor, acompanha processamento e erros. Aluno
reproduz com acesso autorizado; medir 40% por intervalos e tempo plausível, sem alegar
antifraude absoluto. E-mail: ativação, reemissão e recuperação com fila/retry e tokens
protegidos. Mensagens de erro não enumeram contas. Fornecedores ainda não escolhidos.
URLs privadas devem expirar até o vencimento do direito. Provar acesso negado após
vencimento e suspensão com links já emitidos; incapacidade do fornecedor bloqueia
o aceite correspondente, sem prometer revogação instantânea não demonstrada.

## Links

Meet/Zoom/WhatsApp são links externos. Clique pode gerar evento aprovado, não comprova
participação real nem remove membro. Reuniões não dependem de API do Meet/Zoom neste escopo.

## Validade e renovação

Verificar validade no servidor em todos os acessos protegidos; ao vencer, bloquear conteúdos e manter caminho de renovação. Checkout deve distinguir compra inicial/renovação e validar confirmação idempotente. Agendar avisos persistentes 60 dias antes e no vencimento por e-mail e plataforma, com retry, reconciliação e alertas. Não depender de visita do aluno para enviar. Guardar preço do pedido e períodos anteriores. P19–P22 bloqueiam os comportamentos ainda indefinidos.
