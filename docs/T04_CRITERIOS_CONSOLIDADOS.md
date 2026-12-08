# T04 — critérios consolidados e decisões mínimas

Consolidação vigente de 14/11/2026: inicial real validado em 07/11; quatro
respostas/quatro revisões e uma conclusão no dev preservadas na retomada.
Acompanhamento real aguarda 07/12/2026 01:27:46 Brasília. Builds, integração
148/148 e 26 E2E distintos aprovados localmente; smoke dev passou, sem novo envio.
Não equivale a aceite integral ou nova prova Google. A2 definido por Arthur e
reproduzido 2/2 (common/Day) no Test; correção/reparo histórico não autorizados.
Novas importações dev bloqueadas por grant reauthorization_required;
C12 e C13 reais continuam pendentes. Registros datados de 05/11
abaixo são históricos onde divergem desses resultados.

Conferência manual posterior: incremento P03–P06 **ACEITO por Arthur**, sem
aceite integral T04. [Preparação do fluxo Google inicial/acompanhamento](T04_INICIAL_ACOMPANHAMENTO_REAL.md)
e reteste10/10 com relógio controlado não substituem a prova real dos instrumentos.

**Atualização vigente posterior à consolidação: D27–D30 aprovadas por Arthur em
05/11.** P03–P06 não estão mais aguardando as decisões listadas no histórico abaixo.
Gate tem lista fechada; prazo é 30 dias de calendário Brasília/hora local (não720h);
aluno sem consulta própria/edição, conclusão única/extras preservadas; nenhuma
conciliação retroativa nesta entrega. Ver [execução atual](T04_P03_P06_EXECUCAO.md).
P23/P24 isolam atraso/recorrência e calendários excepcionais. Decisão aprovada
não é aceite ou validação técnica automática.

Atualização: 05/11/2026. Arthur considerou conferida a positiva B; **isso não é
aceite integral da T04**. A e nova resposta B têm prova real; B antiga permanece
unlinked/autor nulo. A conciliação proposta não foi aprovada e foi excluída por D30.
Sem T05, Day iniciado,
mudanças Google, commit/push/merge. Esta matriz prevalece sobre listas históricas
de pendências nos registros de 01–04/11.

## Critérios e classe da comprovação

| Critério | Google real / dados importados reais | Apenas local/fixtures | Falta e bloqueador específico |
|---|---|---|---|
| C09: retorno visual não conclui | OAuth real seguido de baseline vazio; importações seguintes vieram da API, não de retorno visual | E2E de retorno forjado com Google desabilitado e validações OAuth de teste; não é prova completa de iframe/postMessage hostis | Não afirmar conclusão/pontos finais inexistentes; contrato T04 exige origem no servidor. Pontos futuros são T05 |
| C10: identidade/associação | A e nova B associadas exclusivamente após vínculo verificado; B enviada sem vínculo ficou sem autor e continua assim após vínculo posterior | B com e-mail/ID A digitado no conteúdo não muda autoria; claims/token inválidos e confirmação concorrente/uso único | Negativo real com texto de A/conta B não foi isoladamente comprovado; colisão específica de identidade Google entre alunos não tem prova própria. Não reenviar só para repetir positivas; trocas de vínculo fora do escopo atual |
| C11: idempotência | A/B e inicial real reprocessados sem duplicar; quatro respostas/quatro revisões e uma conclusão inicial preservadas | Falha/cancelamento após página 1, recuperação, novo host, dois importadores, revisão divergente e v2; conclusão única ancorada, reavaliação A1 e rollback sem duplicação | Queda abrupta de processo/recuperação externa ainda não executadas. C11 integral de pontos por atividade/versão depende T05; não confundir com aceite da importação |
| C12: estrutura/versão | Snapshot v1 permaneceu VERIFIED/active/imutável nas provas reais | Quarentena antes/durante varredura, rollback e novo Form v2 preservando v1 | Prova real exige cópia v2 e cópia negativa/mudança controlada, com ação humana prévia; não editar v1 |
| C13: Day | Nenhuma prova da janela real Google | Quatro fronteiras de envio Brasília e importação posterior | Form separado, data D e teste real de link direto/aba antiga; bloqueia C13. Política de não pontuar é T05, não substitui impedir envio externo |
| C15: inicial/acompanhamento | Inicial real importado em 07/11, conclusão única, gate liberado; abertura antecipada do acompanhamento negada sem URL. Instrumentos próprios cadastrados; acompanhamento com 3 obrigatórias por decisão de Arthur | Gate/calendário Brasília, fronteira controlada, imutabilidade e restrições em Test; regressão e fixtures UI aprovadas; A2 reproduzido sem corrigir | Acompanhamento real somente após 07/12/2026 01:27:46 Brasília; reautorização Google humana necessária para novas importações. Não repetir inicial nem alterar datas dev; correção/reparo histórico A2 depende de aprovação específica |
| C25: consulta autorizada/importação de todas | Admin 200, anônimo 401, A/B 403 anteriormente; agora admin percorreu três páginas reais e Google quatro páginas, todas três respostas presentes inclusive pendente | Paginação sintética e perfis locais já aprovados | Sem bloqueador novo deste escopo; manter controle de acesso nas futuras operações. Resultado não homologa novos perfis/produção |

Evidências: [A](evidencias/T04_PROVA_POSITIVA.md),
[B e preservação](evidencias/T04_PROVA_B.md),
[fixtures](evidencias/T04_RESILIENCIA_VERSOES.md),
[paginação real e consolidação](evidencias/T04_CONSOLIDACAO.md).
Evidências posteriores: [inicial real](evidencias/T04_INICIAL_REAL.md),
[retomada e preservação em 14/11](evidencias/T04_RETOMADA_2026_11_14.md).

## Próximos testes independentes executados nesta rodada

1. **Forms API real sem filtro, pageSize=1:** quatro páginas com contagens
   `[1,1,1,0]`; três IDs únicos e hashes canônicos iguais aos importados. Seguiu
   inclusive página final vazia. Nenhum envio/refresh/cadastro/alteração Google.
2. **API administrativa, limit=1:** três páginas reais, um item cada; cursor final
   nulo, mesmos IDs/estados/autores do banco. Sessão normal admin/CSRF, logout final.
3. **Preservação antes/depois:** contas, dois vínculos, proprietária, formulário,
   três respostas e três revisões iguais por hash; uma pendência B antiga intacta.

A sonda direta comprova o protocolo Google com pageSize=1. O worker permanece
pageSize=100; não foi demonstrado um ciclo de várias páginas reais do worker
com esse tamanho. Não fabricar 101 respostas nem reduzir configuração para simular
volume. Respostas Google não são snapshot transacional: os conjuntos comparados
corresponderam nesta observação; o schema também foi conferido antes/depois.

Nenhuma suíte anterior foi repetida. Queda abrupta de processo e carga elevada
podem ter ensaio adicional isolado, mas não são decisões de negócio nem motivo
para refazer as positivas A/B. Recuperação de falha HTTP externa requer janela
operacional específica, sem revogar consentimentos por iniciativa do agente.

## Ações humanas pendentes, sem iniciar alterações agora

| Ação | Por que depende de Arthur | Resultado esperado |
|---|---|---|
| Cópias v2 e negativa | Criar novos Forms, conferir perguntas/VERIFIED/flags e autorizar operação; impacto apresentado antes | Importação v2 preserva v1; mudança incompatível da cópia negativa gera quarentena e não usa snapshot antigo |
| Rascunho/retomada | Digitar conteúdo fictício, sair/voltar e observar conta/dispositivo; não confundir isso com envio | Medir comportamento Google, sem prometer rascunho próprio ou persistência entre contas |
| Day | Criar cópia própria e combinar participação nas duas viradas reais | [Roteiro exato](T04_DAY_PROVA_REAL.md), sem alterar formulário atual |

Não requer nova ação humana: repetir vínculo A/B, novas respostas positivas A/B,
autorizar proprietária outra vez ou reconciliar B antiga. Essas ações não são
pré-requisito para a paginação/contrato independente já comprovados.

## Histórico de perguntas P03–P06 (superado por D27–D30)

As recomendações abaixo foram apresentadas antes da decisão. A proposta720h e a
conciliação P06 foram rejeitadas para esta entrega; não implementá-las. As regras
vigentes estão em DECISOES D27–D30, não nas recomendações históricas abaixo.

| ID | Pergunta mínima objetiva | Recomendação sujeita a aprovação | Bloqueia de fato | Pode esperar / trabalho liberado |
|---|---|---|---|---|
| P03 | Antes do inicial, quais rotas ficam disponíveis? Conta, vínculo Google, ajuda, compra/renovação e admin ficam fora do gate? Relatos também? | Enumerar rotas permitidas e aplicar bloqueio somente às demais no servidor; preservar recuperação, vínculo, ajuda e admin | Gate inicial/C15 | Não impede paginação, versões e prova Day isolada |
| P04 (SUPERADA por D28: 30 dias de calendário, não 720h) | Acompanhamento abre 720h após envio válido ou após 30 dias de calendário? Se calendário, em qual horário de Brasília? | 720h desde o envio Google válido, não da importação, se aprovado | Fronteira acompanhamento/C15 | Não impede importação/versões/Day. Não implementar prazo presumido |
| P05 | Por instrumento, haverá consulta própria, edição ou reenvio? Se houver mais de uma resposta, qual é vigente? | Até decisão, não habilitar edição/histórico; preservar todas importações e revisões sem pontos extras | Funcionalidade que ofereça esses direitos; regra de resposta vigente ao tratar múltiplos envios/edições | Matriz completa de edição pode esperar se o cliente aprovar explicitamente o escopo sem edição. Configuração de prova com múltiplos envios não aprova regra de produção |
| P06 mínimo | Respostas anteriores/sem vínculo podem continuar pendentes sem associação automática no escopo entregue? Ou conciliação administrativa é obrigatória nesta T04? | Aprovar expressamente pendência controlada; se exigir conciliação, fechar regra antes de implementar | Destino contratual das pendências e eventual funcionalidade de conciliação | B antiga não impede nova positiva nem paginação; não exige conciliar para concluir esses subcenários |
| Retomada Google (histórico; não é a P06 vigente de D30) | É aceitável depender do rascunho Google, com limites reais documentados, sem promessa entre contas/dispositivos? | Testar e declarar o comportamento observado; não prometer API de rascunho própria | Aceite de retomada/limites operacionais do escopo | Não impede importação de submissões concluídas |

### Conciliação explícita (histórico; rejeitada por D30)

A proposta do usuário é compatível como extensão, ainda **sem aprovação**:
pedido explícito admin após vínculo verificado, VERIFIED, e-mail, versão,
completude, ausência de conflito, auditoria e histórico preservado/idempotente.
Faltam delimitar: estados elegíveis (recomenda-se inicialmente unlinked/before_link),
evidência da coleta VERIFIED na época do envio, histórico durável de vínculos,
limites temporais e tratamento de revisão/estrutura/quarentena. O e-mail atual
sozinho não demonstra autoria passada; Forms não retorna sub OIDC do respondente.
Histórico de vínculos atuais/eventos simples não garante rastrear todos vínculos
anteriores. Nada disso foi implementado ou testado como conciliação.

### Pendências que não devem bloquear indiscriminadamente

- Troca/desvinculação geral de contas, aliases e domínios externos: podem ficar
  indisponíveis; bloqueiam habilitar esses fluxos, não a integração Gmail comprovada.
- Escala/SLA/quantidade de proprietários e operação com muitos Forms: falta volume
  esperado e teste de carga para promessa operacional, não para o protocolo paginado.
  Onboarding exige novos Forms por versão, responsáveis e cotas; sem benchmark real.
- P06 de conciliação detalhada pode esperar se pendência controlada for formalmente
  aceita; não resolver a antiga B por conveniência nem marcar P06 toda resolvida.
- P05 de consulta própria não altera o direito atual de todos os admins consultarem;
  não bloquear consultas administrativas já aprovadas.
- Pontuação C11/C13 e fórmula 3FM são trabalhos posteriores; esta rodada não os
  iniciou e não usa sua ausência para alegar falha da importação já comprovada.

## Limitações técnicas, distintas de decisões de negócio

- Snapshot inicial/final não detecta necessariamente mudança temporária de coleta
  para digitada e retorno a VERIFIED entre consultas; requer controle operacional.
- Compatibilidade delimitada 0/3→6/9 dígitos no mesmo milissegundo não prova ausência
  de edição não observada; regra P05 não foi inferida disso.
- Recuperação atual usa transação única/releitura do ciclo, sem cursor durável por
  página. Retry/cancelamento/concorrência são locais comprovados; queda abrupta e
  escala real não foram medidas nesta rodada.
- Fechamento Day no Google, abertura na hora e aba antiga só podem ser aceitos
  após prova real; rejeitar importação fora do dia não cumpre sozinho R19/C13.

Para **aceite integral T04**, permanecem C12/prova real de versão, C13/prova Day
e validação C15 do escopo já decidido por D27/D28. D29/D30 delimitam P05/P06.
Arthur conferir B ou aprovar decisões não aprova automaticamente essas provas.
Atividades independentes avançam dentro da entrega explicitamente autorizada.
