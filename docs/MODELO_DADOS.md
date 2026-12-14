# Modelo lógico proposto, não DDL aprovado

D33 — ordem posterior de Arthur: retirar integralmente a operação Google Forms e OAuth dedicado. Plataforma exclusivamente nativa; tabelas/migrações/evidências anteriores são arquivo histórico, não integração ativa. Esta decisão substitui orientações de coexistência/pausa/sync abaixo. Remoção IMPLEMENTADA/VALIDADO_LOCAL em14/12: backend175/175, regressão navegador44/44, nativos reais6/6, controles30/54/10; builds e schema/histórico preservados. [Evidência D33](evidencias/RETIRADA_FORMS_D33.md).

A migração `20261208220000_PointAwardOwner` vincula `PointAwards.UserId` a `AspNetUsers.Id` com exclusão restrita. A aplicação da chave valida também os registros anteriores. Para o pré-voo em Test, a consulta abaixo deve retornar zero. Se houver registros órfãos, preservar o histórico e investigar a origem antes de aplicar a migração.

```sql
SELECT count(*) FROM "PointAwards" p
LEFT JOIN "AspNetUsers" u ON u."Id" = p."UserId"
WHERE u."Id" IS NULL;
```

| Entidade | Finalidade / integridade |
|---|---|
| Usuario, Perfil | Identidade local e autorização; e-mail normalizado/validado |
| Identidades anteriores (arquivo) | Dados históricos sem provedor ativo ou autenticação externa |
| Sessao | Sessão ativa/revogação concorrente; novas requisições verificam estado |
| Compra, EventoPagamento | Pedido externo, modalidade única, IDs de transação/notificação únicos |
| DireitoAcesso | Compra ou concessão manual, ativação, garantia mínima, início/fim de validade de dois anos, suspensão e origem; não expira em seis meses |
| ConviteAtivacao | Token protegido/expirável/uso único e reemissão sem perder compra |
| Modulo, Aula, Material | Nível I/II, ordem, publicação, histórico e exclusão controlada |
| Video, Upload, Progresso | Fornecedor/processamento e intervalos efetivamente assistidos |
| Live, Gravacao | Clique separado da gravação, cancelamento e janela de disponibilidade |
| Atividade | Identidade lógica e tipo (comum/inicial/30dias/3FM/Day), associação a aula/módulo/data |
| NativeFormVersion | Snapshot nativo de questões/alternativas, estrutura, configuração, disponibilidade e versão |
| Submissao, Resposta | Aluno, ID de resposta externo, instante de envio confiável, versão e estado |
| Configuracao3FM, Resultado3FM | Mapeamentos/parâmetros oficiais versionados; resultado imutável por versão |
| EventoPontuacao | Ledger por aluno/tipo/recurso; constraint única; origem auditável |
| Relato | Autor, texto, instante; sem rota de histórico do aluno |
| Turma, Alocacao | Admin aloca, capacidade protegida em concorrência |
| Aviso, Auditoria | Notificações internas e ações relevantes sem copiar conteúdo privado |
| InboxIntegracao, TentativaProcessamento | Recebimento, retry, erro sanitizado e reconciliação |

Não implementar soma de pontos como campo editável pelo cliente. Saldo deriva do ledger
ou projeção consistente. Reserva para II não é uma compra adicional. Versões de formulários
não geram atividades novas automaticamente. Preservar histórico nas exclusões/despublicações.

## Revisão antes das migrações

Definir timezone (instantes UTC e data Day derivada em Brasília), tipos/limites, FKs,
unicidade, índices para consultas reais, política de soft delete e transações. Crescimento
de JSON de respostas/intervalos deve ser avaliado; não usar banco para armazenar vídeos.
Retenção e exclusão de dados pessoais são pendentes; não configurar purge irreversível.

## Persistência implementada na T03

`PrivateReports`: Id bigint identity/PK, AuthorId obrigatório/FK AspNetUsers com
Restrict, Text obrigatório em coluna text com CHECK char_length entre 1 e 1.000 e
CreatedAt timestamptz UTC obrigatório. Índice (CreatedAt DESC, Id DESC) e índice de
autor. Sem seed de relatos, expiração, soft delete, alteração de usuários ou pontos.
Cursor vem do último registro devolvido/lido do banco, preservando microssegundos
do PostgreSQL; desempate por ID. Não há unicidade autor/texto que impeça relatos
posteriores iguais. Migração PrivateReports somente aditiva; Down é rollback técnico,
não função de exclusão oferecida ao usuário. Política P11 permanece pendente.

## Renovação e avisos — proposta técnica

Modelar pedidos inicial/renovação, valor e moeda registrados, períodos de acesso e origem de pagamento, configuração auditada do preço e notificações por aluno/período/tipo/canal com deduplicação e retry. Não sobrescrever o período anterior nem apagar histórico. Definir a regra de extensão em P19 antes das migrações definitivas.

## Ledger de conclusões Forms

`PointAwards` armazena o aluno, tipo, chave lógica, conclusão de origem, valor
fixo de 10 e instante de aceite. Há unicidade da conclusão e do conjunto
(aluno, tipo, chave). Para o Day, a chave é a data de Brasília do registro
original. Para os demais instrumentos suportados, é a atividade lógica.
A origem tem FK Restrict. A gravação do crédito ocorre dentro da transação da
nova conclusão, inclusive quando há reavaliação técnica e ela é aceita pela
primeira vez. A migração é aditiva e começa com a tabela vazia. Saldo e extrato
são leituras sobre o ledger.

## Catálogo e pagamentos

- Módulos, aulas e materiais preservam IDs após despublicação. Aulas podem ser
  arquivadas, e a origem de vídeo fica vinculada por FK Restrict.
- Turmas e alocações mantêm aluno, admin e instante. Capacidade e admissão
  obtêm lock da mesma turma. A alocação também serializa a decisão por aluno.
- Reuniões, avisos e gravações são registros distintos. O ledger exige uma
  origem compatível por evento (conclusão, reunião ou vídeo) e mantém o valor fixo.
- Direitos têm vigência explícita, autoria e origem de compra opcional. Pedidos
  e eventos financeiros têm referências únicas por provedor e estado auditável.
  Reversão da compra inicial suspende apenas seu direito vinculado.
- Preços têm histórico apensado por admin. Nenhuma migração preenche preços,
  pagamentos, direitos, aulas ou créditos históricos.

## D32 — formulários nativos

Novas tabelas: `NativeFormVersion` (atividade/tipo, versão, revisão concorrente, estado, snapshot JSON tipado com questões/alternativas/metodologia, disponibilidade, vínculo ao catálogo, autoria); `NativeSubmission` (aluno/versão únicos, revisão, respostas protegidas, resultado protegido e instante definitivo); `NativeFormAudit` (ator, ação, versão e instante sem copiar conteúdo sensível). Perguntas e respostas individuais usam IDs estáveis no snapshot e dicionário protegido; validação de tipos/completude no backend. Não há editor SQL ou de expressões.

A migração `20261213214608_NativeFormsPlatform` é incremental: a conclusão existente `GoogleActivityCompletion` mantém sua identidade e recebe `NativeSubmissionId`. `RegistrationId`/`RevisionId` ficam opcionais somente quando a origem é nativa; check exige origem exclusiva, FKs Restrict e índices únicos. Atividade/tipo e ledger continuam compartilhados; tipos incluem `threefm`, sem preencher créditos históricos. Submissão final, resultado, conclusão e pontos compartilham transação. Publicações e respostas finais recebem triggers de imutabilidade. O downgrade técnico não deve ser usado em base com histórico; o procedimento operacional é desativar o módulo e preservar dados.

A instalação limpa e atualização de base anterior com usuário, atividade Google, resposta, revisão, conclusão e ledger fictícios são verificadas por `scripts/verify-native-migrations.mjs`. O ensaio não aponta para o Dev. Resultados efetivos na [evidência](evidencias/FORMULARIOS_NATIVOS_2026_12_13.md).

## Modelo vigente D33

ActivityDefinition e ActivityCompletion são os modelos neutros do domínio usados por gate, pontos e relatórios. LegacyFormVersion, LegacyImportedResponse e LegacyResponseRevision preservam os dados anteriores; LegacyAuthorizationAttempt/LegacyIdentityLink/LegacyOwnerAuthorization são apenas mapeamentos de arquivo sem consumidores de autenticação. Os nomes físicos antigos das tabelas e chaves são mantidos explicitamente para não mover/apagar registros nem invalidar FKs. Não existe importador, vault de fornecedor ou serviço externo registrado. Snapshot/migração de metadados conforme verificação EF desta entrega; não aplicar alterações destrutivas.
