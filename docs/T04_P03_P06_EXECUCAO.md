# T04 — execução das decisões P03–P06 aprovadas

Data: 05/11/2026. Autoridade: D27–D30. Este documento substitui recomendações
anteriores conflitantes de gate/720h/edição/conciliação no escopo aprovado.
Estado: IMPLEMENTADO/VALIDADO_LOCAL e ACEITO por Arthur **somente para o incremento
P03–P06**, após conferência manual. Dev migrado aditivamente e disponível.
Resultados em [evidência](evidencias/T04_P03_P06.md). Não equivale a prova Google
nova de inicial/acompanhamento ou aceite integral T04.

Próximo objetivo preparado em [inicial/acompanhamento reais](T04_INICIAL_ACOMPANHAMENTO_REAL.md):
dois Forms novos, cadastro antes de enviar e validação da espera em Test com relógio
controlado. Aceite deste incremento não encerra os critérios Google restantes.

## Plano e dependências

1. Registrar decisões/requisitos/contratos e pendências residuais P23/P24.
2. Acrescentar definições de atividade e conclusão única com migração aditiva,
   ancorada na revisão válida original; nenhum backfill de proof/respostas antigas.
3. Aplicar gate no servidor e verificar prazo do acompanhamento por calendário
   local; oferecer somente metadados e abertura autorizada ao aluno.
4. Adaptar tela existente para inicial/ajuda/regularização e esconder funções
   bloqueadas; admin cadastra tipos sem modificar Form Google. Sem redesign lateral.
5. Testar Test descartável, revisar QA/segurança, migrar dev preservando baseline,
   conferir API/UI e registrar resultados reais. Sem seed/reset de dev.

Arquivos previstos: Program/GoogleIntegration/GoogleFormsImporter/GoogleModels,
contexto/migração, novo serviço de entrada/conclusões, testes backend; AuthPanel,
novo painel de entrada, cadastro GooglePanel e testes frontend. Escrita backend
atribuída ao especialista; principal edita frontend/docs e integra. Dois subagentes
no máximo; revisores QA/segurança não editam nem acessam dados/segredos reais.

Dependência real: catálogo inicial ainda não configurado no Google de teste.
Form atual t04-forms-prova continua proof e NÃO desbloqueia o aluno. Dev poderá
demonstrar estado fechado inicial_not_configured sem inventar conclusão/benefício.
Provas de gate/liberação positivas desta rodada usarão fixtures explicitadas.

## Critérios de aceite da implementação local

- P03: antes do inicial, só conta/vínculo/inicial/ajuda/logout/regularização ao aluno;
  relatos e demais funções protegidas bloqueadas. Admin preserva permissões, sem
  ganhar permissões exclusivas de aluno. Autenticação/CSRF/callbacks continuam seguros.
- P04: converter envio válido do inicial para America/Sao_Paulo, somar 30 dias
  locais e reconverter ao instante UTC; preservar horário, não contar da importação
  ou substituir por 720h. Não liberar abertura ou conclusão de acompanhamento antes
  desse instante. Sem atraso/recorrência presumidos.
- P05: uma conclusão por aluno/atividade, não por versão; resposta/revisão que a
  originou fica preservada. Conclusão já válida não é substituída por envio adicional
  ou revisão posterior, inclusive quando outra resposta mais antiga chega depois.
  A primeira conclusão validada/registrada é mantida; não se promete reordenação
  retroativa para escolher menor timestamp. Sem ledger/pontos.
- P06: unlinked/before_link continuam pendentes após vínculo posterior/sync;
  nenhuma rota ou execução de conciliação retroativa. B antiga intacta.
- Student DTO não expõe respostas, identificadores de conclusão ou histórico próprio;
  retornar apenas situação/metadados e URL autorizada quando elegível.
- Dados dev: contas/senhas/vínculos/owner/Form/respostas/revisões preservados;
  migração sem exclusão/backfill ou reclassificar Form real. Nenhuma alteração Google/Day.

## Limites preservados

Bloqueio no Reconexão não garante bloqueio de envio por link externo Google:
servidor deve conferir elegibilidade do instante de envio antes de criar conclusão.
Day externo continua prova separada não executada. Calcular horário local inválido
ou ambíguo exige resolução específica (P24), não escolha silenciosa de offset.
Regularização mantém caminho de orientação; não implementa checkout/renovação T07.
Não gerar formulários/atividades recorrentes nem impor bloqueio por atraso (P23).

Retomada/escala/domínios externos/troca geral de conta permanecem limitações ou
trabalhos futuros do trecho correspondente. Conciliação P06 foi expressamente
excluída desta entrega; a proposta anterior não continua aguardando implementação.
