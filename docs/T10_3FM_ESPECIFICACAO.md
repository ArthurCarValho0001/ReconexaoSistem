# T10 — Especificação funcional e técnica do 3FM com Propósito

D33 — ordem posterior de Arthur: retirar integralmente a operação Google Forms e OAuth dedicado. Plataforma exclusivamente nativa; tabelas/migrações/evidências anteriores são arquivo histórico, não integração ativa. Esta decisão substitui orientações de coexistência/pausa/sync abaixo. Remoção IMPLEMENTADA/VALIDADO_LOCAL em14/12: backend175/175, regressão navegador44/44, nativos reais6/6, controles30/54/10; builds e schema/histórico preservados. [Evidência D33](evidencias/RETIRADA_FORMS_D33.md).

**Versão:** 1.0 — 13/12/2026  
**Autoridade:** Arthur Carvalho, coordenador técnico, aprovou expressamente nesta data o modelo proposto na conversa e autorizou documentar e publicar. Não constitui ata independente do cliente.  
**Estado:** metodologia aprovada por Arthur; implementação e homologação pendentes. Instrumento (40 perguntas e alternativas) ainda não recebido.

## 1. Escopo e prevalência
Complementa R20–R22, R28, R33, D08, D10, D14–D16, D27–D30, P08 e T10 (C23/C24). Substitui a espera por definição externa da fórmula, faixas, arredondamento, empates e textos-base nos pontos expressamente aprovados. O material original do cliente, se recebido, deve ser comparado; divergências não podem ser ocultadas. Preservar os demais requisitos. Reconexão III fora do escopo.
- Instrumento adicional, distinto de Inicial, Acompanhamento e Day; 40 perguntas obrigatórias, cinco dimensões, quatro pilares: Fé, Forma, Força e Mudança.
- Reconexão administra perguntas, alternativas, versões e preenchimento; rascunho/retomada persistem no servidor. Não há fornecedor externo de formulários.
- Acesso conforme direito vigente e gate inicial D27; 3FM incompleto não bloqueia outras áreas nem é pré-requisito específico do II.
- Uma conclusão válida por aluno/instrumento, +10 pontos uma única vez, independentemente do resultado. Sem nova tentativa aprovada, sem recálculo retroativo, sem consulta/edição das respostas brutas pelo aluno. Aluno titular vê sua devolutiva; admins autorizados consultam respostas e resultados; outros alunos nunca.
- Finalidade educacional de autoconhecimento, não diagnóstico, aprovação/reprovação ou instrumento psicométrico validado.

## 2. Cálculo aprovado
Para cada dimensão, R = 100 × Σ(r_i × p_i) / (4 × Σ p_i), com r_i entre 0 e 4 e peso positivo p_i. Peso inicial 1 para todas as perguntas. Escala sugerida e aprovada para enunciados de frequência: Nunca=0, Raramente=1, Às vezes=2, Frequentemente=3, Sempre=4. Se alternativas reais forem diferentes, mapear explicitamente a escala sem alterar enunciados. Pergunta de direção negativa usa 4 − r_i somente quando identificada na configuração revisada; nunca inferir automaticamente em execução.
Cada dimensão é normalizada separadamente, inclusive quando há números distintos de perguntas. Não calcular com denominador zero, itens ausentes, inválidos ou sem vínculo.
Usar decimal no backend, preservar numerador/denominador e versão. Exibir duas casas decimais com MidpointRounding.AwayFromZero; classificar pelo valor não arredondado. Comparar razões sem arredondamento prematuro; empate real mantém todos os destaques. Explicar a classificação se a exibição arredondada coincidir com fronteira.
A relação cinco dimensões → quatro pilares não está disponível no material atual. Após receber as perguntas, a coordenação técnica preparará a matriz semântica pergunta/dimensão/pilar, direção e alternativas, com justificativas e vetores; propor a agregação coerente com a normalização aprovada e registrar a decisão antes da publicação real. Não inventar nomes das cinco dimensões, associação ou fórmula de agregação como se fossem oficiais. Não bloquear o motor genérico enquanto se aguarda o instrumento. Nenhum índice global obrigatório foi aprovado; exemplos globais abaixo são somente vetores aritméticos.

## 3. Faixas e devolutivas
Limites inferiores inclusivos; superiores exclusivos, salvo 100 inclusivo. Sem lacunas ou sobreposições.

| Intervalo | Classificação | Texto-base |
|---|---|---|
| [0,20) | Despertar | Suas respostas indicam uma oportunidade de dedicar mais atenção a esta área. Pequenas atitudes podem iniciar um processo significativo de transformação. |
| [20,40) | Reconexão | Você está construindo uma conexão mais consciente com esta área da sua vida. Continue desenvolvendo hábitos que favoreçam seu crescimento. |
| [40,60) | Desenvolvimento | Suas respostas demonstram avanços importantes. A continuidade e a prática podem contribuir para fortalecer ainda mais essa dimensão. |
| [60,80) | Fortalecimento | Você demonstra uma percepção positiva nesta área. Preserve as atitudes que contribuíram para esse resultado e continue evoluindo. |
| [80,100] | Plenitude | Suas respostas indicam uma área percebida como fortalecida. Continue cultivando esse equilíbrio e reconhecendo novas oportunidades de crescimento. |

Faixas educacionais convencionais, não clinicamente validadas. Preparar textos específicos por pilar e faixa com base no instrumento recebido; não inferir evolução temporal de uma única resposta, nem fazer diagnóstico. Textos específicos e matriz final são entregas da coordenação, não novos pedidos obrigatórios ao cliente além do instrumento; ambiguidades materiais devem ser sinalizadas.

## 4. Experiência do aluno
Resultado somente após conclusão válida: título 3FM com Propósito, mapa de desenvolvimento, radar de quatro pilares, barras com percentual e classificação, resultados das cinco dimensões, devolutivas, principais destaques e oportunidades (todos os empates), confirmação dos +10 pontos. Identidade azul-escuro/preto, logo e navegação existentes, responsivo; rótulos textuais além das cores, alternativa textual ao radar. Estados de carregamento, indisponibilidade, formulário ainda não publicado e erro sem expor dados. Exemplo visual fictício: Fé 85%, Forma 72%, Força 68%, Mudança 49%; não é vetor do instrumento nem resultado real.

## 5. Administração
Configuração parametrizada, sem editor de expressões arbitrárias. Perguntas editadas no editor nativo; vincular IDs estáveis de itens/alternativas à versão, dimensões/pilares, pesos, valores 0–4, direção, faixas, nomes e devolutivas. Configurar somente parâmetros suportados pela metodologia; validar antes de publicar. Rascunho de configuração, simulação e histórico de versões. Versão publicada e resultados anteriores imutáveis; alterações criam nova versão e não reabrem tentativa nem mudam chave de pontuação. Pontos fixos em 10, sem concessão manual. Rejeitar faixas inválidas, pesos não positivos, IDs duplicados/ausentes, alternativas não mapeadas, dimensões vazias, configuração incompleta ou incompatível. A configuração de teste deve permanecer explicitamente fictícia e não publicável como instrumento oficial.

## 6. Arquitetura e segurança
Reutilizar ASP.NET Core/.NET 10, EF Core/PostgreSQL, React/TS/Vite, identidade da sessão, políticas de acesso, ledger e versionamento existentes. Inspecionar código antes de definir nomes de arquivos/entidades/rotas. Propor migrações aditivas se necessárias, constraints de titularidade e unicidade, snapshot imutável de configuração, submissão/revisão e resultado. Processamento no servidor, nunca confiar em pontuação ou identidade enviada pelo navegador. Validar titularidade, versão, elegibilidade, completude e configuração antes da conclusão. Resultado, conclusão e lançamento de pontos atômicos e idempotentes, inclusive concorrência, rollback e replay. Respostas arquivadas anteriores são preservadas sem reconstruir autoria ausente ou substituir conclusões. CSRF, autorização por recurso, logs sem respostas/tokens, dados fictícios em Test; preservar Dev e histórico. Sem serviço externo adicional, pacote pago ou mudança de regras comerciais.

## 7. Vetores sintéticos e critérios de aceite
Para 40 itens de peso 1, todos com 0/1/2/3/4: soma 0/40/80/120/160, percentual 0/25/50/75/100, classificação Despertar/Reconexão/Desenvolvimento/Fortalecimento/Plenitude. 20 zeros + 20 quatros = 80/160 = 50%; 39 itens = incompleto, sem resultado/pontos. Dimensão de oito itens [4,3,2,4,3,2,3,3] = 24/32 = 75%, Fortalecimento. Vetor ponderado [4,0] com pesos [1,3] = 25%; invertido 0→4, 4→0. Testar limites 0,20,40,60,80,100 e imediatamente abaixo/acima quando representáveis, arredondamento 12,345→12,35, empate real e diferença mascarada pela exibição, dimensão com quantidades diferentes, configuração inválida, versão incompatível, dados ausentes e alternativa desconhecida.
Critérios: cálculo determinístico e reproduzível; cinco dimensões e quatro pilares conforme matriz final; relatório acessível; configuração validada/versionada; resultado histórico inalterado; +10 único inclusive concorrência/reimportação; aluno A/B/admin/anônimo e gate/vigência; sem regressão dos demais formulários/Day; rollback; migração em PostgreSQL Test; build, testes unitários/integrados e Playwright com API real em desktop/mobile; auditoria de dependências; preenchimento nativo real e comparação com vetores finais antes de aceite C23/C24. Nenhum aceite formal por mocks.

## 8. Plano de entrega
1. Inventariar código e contratos, arquivos envolvidos, dependências e critérios antes de alterar.
2. Implementar motor genérico, validação, persistência/versionamento, configuração administrativa e relatório usando fixtures sintéticas em Test.
3. Executar regressão e segurança; documentar resultados reais e pendências.
4. Receber de Arthur as 40 perguntas e alternativas; coordenação prepara matriz completa (IDs, dimensões, pilares, direção, pesos, valores, agregação e devolutivas específicas) e vetores finais. Se o material não permitir classificação inequívoca, registrar a ambiguidade para revisão de Arthur, sem simular certeza.
5. Configurar instrumento real, validar preenchimento nativo, resultados e pontos; homologar. Não publicar configuração fictícia em Dev/produção.
6. Atualizar documentos de requisitos/decisões/pendências/status e critérios; PR revisado, merge após autorização aplicável.

## 9. Limites
P08 parcialmente resolvida quanto à metodologia; conteúdo, mapeamento final, vetores finais e prova real permanecem pendentes. R33 parcialmente resolvido. C23/C24 não recebem aceite nesta documentação. Nenhuma mudança em código, banco, credenciais ou formulários nesta publicação. Demais pendências permanecem independentes.

## D33 — operação nativa

Não reintroduzir integração externa a partir de branches concorrentes. Motor aritmético permanece nativo; instrumento/matriz/vetores oficiais continuam condição de homologação metodológica.
