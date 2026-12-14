# Integrações: estratégia e fronteiras

## Formulários

Todos os instrumentos funcionam nativamente, com identidade da sessão, validação e pontuação no servidor. Nenhum fornecedor externo de formulários integra a operação. Dados anteriores ficam arquivados, sem sincronização ou revogação externa.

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
