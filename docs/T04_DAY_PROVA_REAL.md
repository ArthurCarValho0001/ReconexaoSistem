# T04 — roteiro da prova real Day (não iniciado)

Estado em 05/11/2026: PREPARADO, NÃO EXECUTADO. Nenhum Form criado/modificado,
publicação alterada ou teste Day iniciado pelo agente. R19/C13 permanece pendente.

## Pré-requisitos e impacto a combinar antes da operação

Arthur escolhe uma data futura **D**, com disponibilidade na abertura e no
fechamento, e confirma o procedimento antes de mudar Google. Conta: proprietária de
teste. Respondentes: Google A/B já vinculados, em contextos
independentes (janelas do mesmo perfil compartilham cookies). Não refazer vínculos
ou revogar grant. Não usar o Form t04-forms-prova v1 como Day.

Impacto proposto: criar **um formulário separado de teste**, acessível somente às
contas de prova, com perguntas fictícias; abrir/fechar apenas esse Form e gerar
respostas fictícias identificadas como prova, sem pontuação/comercialização. Nada
será apagado. Cópia/registro/data/link ainda não existem e devem ser conferidos
antes da execução. A autorização atual de leitura da proprietária é suficiente
para consultar a nova cópia que ela possuir; não adicionar escopos de escrita.

## Configuração necessária — ação de Arthur na conta proprietária

1. Criar cópia separada, conferir título/data D e cinco perguntas obrigatórias;
   coleta de e-mail **Verificados**, edição após envio **desabilitada**, resumo
   público **desabilitado**, limite de uma resposta **desabilitado** e nenhum
   limite por quantidade. Autorizar A/B como respondentes. Baseline zero respostas.
2. Manter sem aceitar respostas antes de D. Conferir **Publicado → Aceitando
   respostas → Definir data de encerramento ou limite** e programar fechamento
   para **D+1 00:00 Brasília**. Verificar o fuso exibido e equivalência UTC; se
   ambíguo ou indisponível, parar e informar, sem instalar add-on ou inventar fuso.
3. Enviar apenas ID de edição, link de resposta e D ao agente; não enviar códigos,
   tokens ou conteúdo. Registrar no local como day com dayDate D, versão/snapshot
   próprios **antes dos envios**, após conferir esta preparação. Cópia nova não
   altera o snapshot v1 nem cria pontos. Não cadastrar automaticamente nesta etapa.
   A interface desta rodada não oferece cadastro Day. O futuro cadastro será feito pelo
   operador/admin via API existente `POST /api/admin/google/forms/catalog`, com
   sessão/CSRF normais e kind=day/dayDate=D, após aprovação da data/procedimento.
   Não há seletor Day disponível nessa tela, nem endpoint novo a implementar aqui.
4. Ensaios de poucos minutos são opcionais e separados; não substituem as viradas
   de data. Nenhum ajuste no relógio da máquina ou fuso do sistema.

## Janela e ações em tempo real

Ajuste de 07/11/2026 (D27): envios positivos usam somente a conta A, que já concluiu o
inicial real. B ainda não concluiu o inicial; qualquer resposta Day de B fica
`before_initial` e não gera conclusão, por isso B participa apenas dos cenários
negativos (link fechado e aba antiga). O segundo envio de A em D (23:59:30) deve ficar
`associated`, mas não gera nova conclusão (P05/D29: uma conclusão por atividade).

Janela requerida: `[D 00:00:00, D+1 00:00:00)` em **America/Sao_Paulo**.
Em novembro/2026, corresponde a `[D 03:00:00Z, D+1 03:00:00Z)`.
Datas definitivas só após escolha D; não converter usando timezone do servidor.

| Brasília | Quem / ação no link direto da cópia | Esperado |
|---|---|---|
| D-1 23:59:30 | B abre link direto sem passar pelo Reconexão | Google mostra fechado e não permite enviar |
| D 00:00:00 | Proprietária habilita aceitação; A recarrega e envia uma resposta fictícia completa | Registrar horário real da abertura, eventual atraso e timestamp Google dentro de D |
| D 23:58 | B abre nova aba, preenche outra tentativa e deixa aberta sem enviar | Aba preparada antes do fechamento; nenhum limite de quantidade pode mascarar o teste |
| D 23:59:30 | A envia uma resposta fictícia completa por outra aba | Google registra envio em D; processamento posterior não retira elegibilidade |
| D+1 00:00:00 em diante, primeira tentativa possível, registrar horário exato | B tenta enviar pela aba que ficou aberta | Google deve negar; nenhum novo responseId correspondente |
| D+1 00:00:10 | B abre link direto em aba nova | Form fechado; nenhuma possibilidade de novo envio |
| D+1 após a virada | Agente consulta todas as páginas e reconcilia contagens/instantes, sem alterar associação antiga | Submissões válidas importadas com dayDate D, sem resposta aceita fora da janela |

Para comprovar **envio às 23h59 processado no dia seguinte** de forma inequívoca,
planejar antes uma pausa local curta do leitor/API da prova entre 23:58 e 00:01,
retomando depois da virada. Isso causa indisponibilidade local temporária, não
fecha o Google nem revoga consentimento; exige janela operacional combinada e
preservação de dados. Não executar essa pausa agora. Sem pausa ou outra evidência
equivalente, se worker importar ainda em D, não alegar processamento posterior.

Abertura manual pode atrasar: registrar o instante observado, não declarar abertura
exata por intenção. Fechamento programável não garante precisão observada. Não
inventar tolerância de alguns segundos nem mudar a regra de negócio. As tentativas
amostram a fronteira; registrar sua resolução, sem prometer garantia temporal/SLA
universal. Se houver envio aceito fora de D, C13 falha mesmo que backend o recuse.

## Critérios de aprovação e evidências mínimas

- Antes de D: link direto bloqueado, confirmado por observação/contagem API.
- Durante D: envio completo válido aceito, timestamp Google dentro da janela e
  associação correta ao vínculo verificado/versão Day; snapshot correspondente.
- Na virada: aba aberta e link novo bloqueados, sem resposta adicional aceita
  após o fechamento nas tentativas observadas; timestamps de cada tentativa.
- Submissão válida de A em 23h59 preserva elegibilidade se recebida em D+1, usando
  instante de envio em Brasília, não receivedAt/processamento.
- Contagens/IDs comparados em memória antes/depois, inclusive pendentes; ausência
  de duplicação/revisões inesperadas; nenhuma resposta do Form v1 tocada.
- Registrar mensagens sanitizadas e horários. Não guardar textos, tokens, sub ou
  links de edição de resposta. Confirmação visual não substitui conferência API.

Falha/ambiguidade em abertura/fuso/aba antiga: registrar BLOQUEADO/FALHOU no trecho
correspondente e parar para decisão; não excluir resposta, trocar relógio, contratar
serviço ou substituir a regra por apenas negar pontos. Pontos C13 pertencem T05
e não serão implementados nesta prova.

Referências oficiais já conferidas na preparação:
[Google: controles e fechamento](https://support.google.com/docs/answer/139706?hl=en),
[fechamento nativo por data/hora](https://workspaceupdates.googleblog.com/2026/01/forms-stop-collecting-responses.html).
Disponibilidade concreta e fuso da conta serão validados por Arthur na cópia;
estas fontes não comprovam resultado de Day ainda não executado.
