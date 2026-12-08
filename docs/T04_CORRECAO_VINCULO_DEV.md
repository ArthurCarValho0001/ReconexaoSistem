# T04 — proposta de correção pontual do vínculo A em dev

Preparado em 02/11/2026, revisado em 04/11/2026.
Estado em 04/11/2026: EXECUTADO NO DEV, após aprovação, testes e revisão.
Um vínculo incorreto removido; aguardando nova autorização Google humana de A.
Arthur confirmou que A deve usar o endereço originalmente informado (um `o` ao
final da parte local) e pediu procedimento antes de qualquer alteração. A conta
Google efetivamente vinculada tem um `o` adicional. Não houve autorização para
remover/trocar o vínculo na etapa inicial. Em 04/11, Arthur autorizou explicitamente
preparar, testar e executar a correção apenas em Development/dev para A, exigindo
baseline atual e backup recuperável antes de remover. Endereços completos/sub
não são registrados aqui.

## Estado conferido

Leitura no dev em 15:55:01 Brasília: um vínculo para aluno local A, correspondente
à conta divergente conhecida, zero importações/associações de respostas, owner
authorized e t04-forms-prova v1 active/LastError null. Banco reconexao_dev.
Isso permite propor correção técnica isolada da prova, sem criar regra geral P06.
O estado precisa ser reconferido no instante da execução.

Não editar o texto do e-mail no registro existente: subject/issuer foram provados
para outra conta Google e não podem ser reaproveitados para o endereço desejado.
A conta correta deverá passar por nova autorização OIDC e confirmação explícita.

## Procedimento proposto após autorização específica

1. Preparar e testar em test isolado uma operação de manutenção explícita. Modos
   restritos a Windows: Test com 127.0.0.1:55433/reconexao_test/reconexao_test_app
   e Development com 127.0.0.1:55432/reconexao_dev/reconexao_dev_app.
   O utilitário pontual foi implementado como CLI, sem expor
   rota de troca. Recusar produção, usuário/perfil divergentes, vínculo diferente
   do esperado ou existência de respostas. Não criar política geral de substituição.
2. Confirmar nova consulta completa bem-sucedida/baseline vazio do Form pela API,
   sem envio de respostas. Pausar somente a API/worker dev identificada, preservando
   frontend, PostgreSQL e volume. Confirmar término do processo/worker e ausência
   de consultas em andamento antes de prosseguir. Isso evita concorrência da
   importação na manutenção. O baseline de 02/11 não substitui esta conferência.
3. Preservar o vínculo anterior em arquivo protegido pelo vault Google/DPAPI, sob
   local-data/google-forms-prova/repairs/, ignorado pelo Git e restrito ao usuário.
   Incluir identidade/instante originais para auditoria/recuperação local, sem
   imprimir conteúdo ou compartilhar. Verificar por leitura e decriptação DPAPI,
   comparando conteúdo e metadados em memória com o vínculo de origem. Falha ao
   gerar/decriptar/conferir backup impede alteração. Não mexer nas chaves
   T02/Google nem no JSON OAuth.
4. Em uma transação curta, com locks compatíveis com confirmação/sessão, reconferir
   usuário local A, perfil aluno, vínculo exato anterior e zero respostas/revisões.
   Registrar evento técnico de correção autorizada sem dados privados; remover
   somente a linha GoogleIdentityLink desse A, exigindo exatamente uma remoção.
   Ordem de locks compatível com Confirm: tentativas link de A em ordem estável,
   linha do usuário A, advisory lock de confirmação, linha do vínculo. Comparar
   vínculo completo (usuário/issuer/subject/e-mail/data) com o backup esperado e
   reconferir zero respostas/revisões dentro da transação.
   Não reescrever e-mail/subject.
   Invalidar tentativas OAuth link pendentes desse A preservando seus registros
   e auditoria; limpar conteúdo temporário. Revogar somente sua sessão local para
   que candidatas/sessões anteriores não possam ser reutilizadas. Sem reset de senha.
   Qualquer divergência causa rollback; não atuar sobre B ou outros usuários.
5. Reiniciar a mesma API dev, confirmar owner/catálogo/dados preservados e A sem
   vínculo. A entra novamente com sua conta local e inicia Vincular conta Google;
   escolhe o endereço correto e confere caractere a caractere a candidata antes
   de confirmar. Se outra conta aparecer, não confirmar e interromper a prova.
6. Verificar novo vínculo por sessão/API/DB/auditoria: mesma conta local A, novo
   subject Google validado por OIDC e e-mail correto, nova data de vínculo e
   tentativa consumida. Confirmar baseline antes dos futuros envios; nenhum envio
   anterior ao novo vínculo deve ser associado retroativamente por esta manutenção.

## Preservação e falhas

- Contas, senhas, conta B, owner/grant, catálogo/snapshot/versão do Form, histórico
  de auditoria, PostgreSQL e volume preservados. Não chamar revogação Google por
  projeto, que é operação distinta e desnecessária aqui.
- A autorização removida é somente o vínculo no Reconexão; não se afirma revogar
  consentimento no Google. Não alterar a conta Google, acesso ao Form ou respostas.
- Operação DB falhou: rollback mantém estado anterior. Se remoção local tiver sido
  concluída e o novo OAuth falhar, deixar A sem vínculo e diagnosticar; não restaurar
  automaticamente a identidade divergente nem apagar um novo vínculo válido.
- Sem commit/push/merge/publicação, limpeza de dev ou concessão de pontos/acesso.
- Só executar após aprovação específica de Arthur ao procedimento. P06 continua
  aberta para trocas/desvinculação/histórico fora desta correção fictícia local.

Critério de sucesso futuro: A vinculado pela prova OIDC ao endereço pretendido,
histórico preservado, nenhum recurso de outro usuário alterado e baseline íntegro.

## Revisão e execução em 04/11/2026

Agente `/root/t04_revisao_seguranca_impl`, tipo seguranca, somente leitura de
documento/código, sem banco, segredos, testes ou edição. Sem bloqueador conceitual;
ajustes de ambientes, backup verificável, pausa efetiva, locks, contagem de remoção
e baseline atual incorporados acima. Isso não valida um utilitário que ainda não
existia na revisão do plano. A aprovação específica posterior de Arthur autorizou
preparação/testes/execução. A operação foi implementada e revisada novamente.

- Código: GoogleDevLinkRepair.cs, branch CLI em Program.cs, launcher privado de
  dados scripts/google-dev-link-repair.mjs e comando local.mjs repair-google-proof-link.
- Build sem avisos/erros; 21/21 testes focais passaram. Regressão anterior ao último
  teste adicional: 92/92, sem afirmar execução única de 93 casos.
- Testes incluem sucesso/preservação, alvo/ambiente/identidade divergentes,
  baseline inválido ou com respostas, backup existente/não recuperável pelo
  keyring persistido e rollback após remoção. Testes somente no banco descartável.
- Segurança e QA revisaram sem editar ou acessar segredos. Dados específicos
  saíram do launcher versionável para configuração local ignorada e fingerprint;
  porta API verificada em IPv4/IPv6, processo API ausente antes da manutenção.
- Execução aprovada retornou repaired, removedLinks=1, invalidatedAttempts=0.
  Não havia tentativas pendentes; estados históricos usados/expirados preservados.
  Sessão anterior A revogada, zero respostas/revisões antes/depois e auditoria
  google_link_cleared_dev_proof registrada uma vez.
- Baseline real renovado pela Forms API às 13:28:25 Brasília de 04/11, sucesso
  sem filtro temporal, zero respostas, sem erro; backup gravado/cifrado e
  recuperado por novo vault DPAPI antes do DELETE.
- Hashes e contagens comprovaram senhas/perfis/contas, outros usuários/vínculos,
  identidade/autorização proprietária, estrutura do Form, relatos e prefixo de
  auditoria preservados. Mesmo container/volume e arquivo local de senhas.
- Backup e chave permanecem privados/ignorados; conteúdo, chave e caminho efetivo
  não foram exibidos. API/UI dev reiniciadas, HTTPS validado 200 nas duas portas.

Etapa restante: Arthur autoriza a conta Google correta na sessão local A e confere
a candidata antes de confirmar. Não houve confirmação automática nem novo vínculo
criado pela manutenção. T04/P06 continuam abertas.
