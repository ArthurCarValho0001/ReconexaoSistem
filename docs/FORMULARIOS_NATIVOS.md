# Gerenciador nativo de formulários — especificação consolidada

Autoridade: missão expressa de Arthur em 13/12/2026. Base auditada: `origin/main` em `1fb907f76425b36870aa7d611eff5275e8d86aed`. Branch `feat/native-forms-platform`, worktree isolado. Este documento especifica o escopo; a evidência registra o que foi efetivamente implementado e validado. Não representa aceite.

## Operação exclusivamente nativa — D33

Por ordem expressa de Arthur, foram retirados a integração Google Forms, OAuth/vínculo dedicado, importação/sincronização, worker, rotas, menus e comandos locais. A sessão autenticada identifica respostas. Não há dependência de serviço externo para criar, responder ou calcular instrumentos. Dados, IDs, conclusões e pontos de origem anterior ficam arquivados; sua preservação não implica integração ativa. Migrações e evidências históricas não são instruções para reativar serviços.

As categorias são fixas: `initial`, `followup`, `day`, `threefm`, `common`. O administrador controla conteúdo e disponibilidade, sem alterar pontos, fórmula, gate, categorias ou identidade do aluno. Sem imagens, lógica condicional, expressões livres ou temas individuais. Conteúdo existente e identidade visual são preservados.

## Ciclo de vida e dados

Cada atividade tem identidade lógica estável entre versões e origens. Uma versão nasce rascunho, pode ser publicada e posteriormente arquivada. Publicado não muda conteúdo. Alterações originam novo rascunho; duplicação cria outra atividade explicitamente identificada. Exclusão somente de rascunho sem histórico. Edição/publicação exige revisão esperada para evitar sobrescrita silenciosa.

Perguntas têm IDs estáveis, título, obrigatoriedade e ordem. Tipos: texto curto/longo, escolha única/múltipla, booleano e escala. Opções têm IDs e ordem; o 3FM associa valores 0–4. Rascunhos de resposta são privados por aluno/versão, persistidos no servidor e retomáveis; não pontuam. A versão iniciada permanece disponível enquanto a política permitir. Publicar uma versão nova não reabre uma conclusão nem invalida automaticamente um preenchimento iniciado. Arquivar/fim da janela impede novos envios, preservando fatos anteriores.

Respostas definitivas não são editáveis. Aluno consulta apenas o próprio resultado 3FM; respostas brutas finais são administrativas conforme D29/D31. Rascunho próprio pode ser lido enquanto elegível. Relatos da Home não participam do motor e mantêm sua privacidade original.

## Políticas por categoria

- Inicial: obrigatório; único instrumento lógico; permite acesso pré-gate apenas à própria categoria. Conclusão válida libera o gate imediatamente.
- Acompanhamento: reusa `EntryPolicy.FollowUpAvailableAt`: 30 dias locais em America/Sao_Paulo desde envio inicial, preservando horário. Sem recorrência automática/bloqueio por atraso.
- Day: cinco perguntas obrigatórias; servidor confere a data Brasília em cada leitura/gravação/envio. Uma pontuação por aluno/data entre todas as versões, respeitando créditos históricos. Ausência não bloqueia outras áreas.
- Exercícios: direito vigente e publicação/nível do módulo ou aula associados. Mesma atividade não pontua por nova versão.
- 3FM: 40 questões obrigatórias de escolha única, cinco dimensões nomeadas pelo administrador e quatro pilares fixos Fé/Forma/Força/Mudança. Todos os vínculos, valores, pesos positivos e inversões são explícitos. Validação completa antes da publicação e do cálculo. Nenhuma pergunta oficial é inventada.

## 3FM e limite de homologação

Reutilizar o motor decimal D31. Normalização protegida: `100 × Σ(resposta efetiva × peso) / (4 × Σpeso)`; inversão explícita `4 − resposta`. Exibir duas casas AwayFromZero; classificar pela razão não arredondada. Faixas fixas: [0,20), [20,40), [40,60), [60,80), [80,100]. Preservar numerador, denominador, empates reais, versão e devolutivas não clínicas. Pontos de progressão são sempre 10 pela conclusão, independentes da classificação.

A missão acrescenta resultado geral. A aplicação da normalização aos itens de cada pilar e ao conjunto geral é uma decisão técnica para disponibilizar a infraestrutura requerida; a associação semântica final e a agregação oficial permanecem sujeitas à conferência metodológica. Não declarar homologação definitiva sem instrumento/matriz/vetores oficiais. Configurações sintéticas são identificadas e não podem se tornar instrumentos oficiais; publicação de fixture somente no Test explicitamente habilitado.

## Integridade, segurança e operação

Conclusão compartilhada na estrutura existente, com exatamente uma origem legada ou nativa. Mesma unicidade aluno/atividade e mesmo `PointAwards`; Day usa chave data. Transação abrange resposta final, resultado, conclusão e pontos. Locks, restrições únicas e tokens de revisão protegem concorrência, replay e versão. Nenhum backfill ou recálculo de pontos históricos.

Backend autentica sessão/perfil/titularidade; escritas exigem CSRF. Limitar JSON, textos, opções e perguntas; recusar configurações e respostas desconhecidas. Renderizar texto literalmente, não HTML. Exportação administrativa CSV auditada, com escaping de aspas e neutralização de células de fórmula. Logs não contêm respostas, dados pessoais ou segredos. Rascunhos/respostas sensíveis são protegidos em repouso com chaves persistentes existentes. Retenção/exclusão definitiva de dados pessoais continua pendente; sem purge automático.

Não há adaptador ou flag que reative a integração retirada. Desabilitar o módulo nativo não apaga dados. Tabelas antigas continuam apenas para integridade referencial e preservação histórica; nenhuma autorização externa é revogada automaticamente.

## Critérios de aceite técnico

1. Administrador cria, edita, ordena, duplica, simula, publica, versiona, arquiva e consulta/exporta, com revisão concorrente e histórico protegido.
2. Aluno sem Google responde inicial nativo; gate muda apenas após envio válido. Demais categorias validam acesso/janelas no servidor.
3. Rascunhos retomam sem pontos; envio final imutável/atômico e replay não duplica fatos ou ledger, inclusive legado/nativo.
4. 3FM calcula valores determinísticos, inversão/pesos/fronteiras/empates e mantém resultado histórico, com radar e alternativa textual.
5. Migrations aditivas passam em PostgreSQL Test vazio e anterior representativo; Dev preservado com backup antes de atualização.
6. Builds, regressão backend/Playwright, segurança e auditorias registram resultados reais. Lacunas são explícitas; aceite pertence a Arthur.

## Trabalho concorrente

O PR#12 contém uma integração externa que foi explicitamente retirada por D33. Não integrar seu importador, telas ou serviços. O motor aritmético reaproveitado permanece independente e nativo. Qualquer integração de branches deve preservar esta retirada e as migrações/históricos.
