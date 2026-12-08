# Referência visual indicada por Arthur

Registro em 02/11/2026, durante T04. Arthur reiterou que a aplicação precisa ser
fiel ao protótipo em https://arthurcarvalho0001.github.io/Reconexao/.
Essa é referência obrigatória para layout; a interface provisória T01–T04 não
foi aprovada como equivalente visual. P18 fica parcialmente instruída, não encerrada.

## Fonte consultada e limites da inspeção

O leitor web não conseguiu abrir a página publicada. Acesso ao navegador também
indisponível na sessão: native pipe e browser access host não disponíveis. Não foi
obtida captura visual do protótipo, nem feita comparação renderizada desktop/mobile.

Foram consultados pelo conector GitHub, somente leitura, `index.html`, `styles.css`
e trechos de `app.js` do repositório público
https://github.com/ArthurCarValho0001/Reconexao . O `main` consultado estava no commit
`1379295152281a4d2793036c84e8018d3a84d5ac` (23/10/2026 UTC). Isso fixa a referência
de fonte inspecionada; NÃO comprova sozinho qual commit está publicado no Pages.

Fontes:

- [HTML](https://github.com/ArthurCarValho0001/Reconexao/blob/1379295152281a4d2793036c84e8018d3a84d5ac/index.html)
- [CSS](https://github.com/ArthurCarValho0001/Reconexao/blob/1379295152281a4d2793036c84e8018d3a84d5ac/styles.css)
- [Estrutura de telas](https://github.com/ArthurCarValho0001/Reconexao/blob/1379295152281a4d2793036c84e8018d3a84d5ac/app.js)

## Características identificadas no código do protótipo

| Elemento | Referência inspecionada | Diferença atual da aplicação |
|---|---|---|
| Entrada | Tela escura própria, símbolo/wordmark Reconexão e opções aluno/admin | Hero textual e autenticação/módulos empilhados numa página provisória |
| Área autenticada | Shell com sidebar azul, topbar/breadcrumb e conteúdo separado | Conta, relatos e Google permanecem numa coluna sob o hero |
| Paleta interna | Navy `#082e56`, teal `#246e6b`, folha `#578b67`, fundo claro `#f1f6f3`, cartões brancos | Fundo escuro uniforme e controles azuis |
| Marca/tipografia | SVG `assets/reconexao-symbol.svg`, wordmark serifado e corpo DM Sans | Marca R textual/circular e fonte system-ui |
| Componentes | Cartões/painéis com bordas suaves, raio 16px, botões teal com raio 10px, grids e tabelas | Painéis técnicos com separadores e botões provisórios |
| Responsividade | Sidebar 252px/215px, navegação horizontal abaixo de 770px e grids adaptados | Ajuste básico de padding e largura da coluna |

Essas diferenças são achados de fonte, não resultado de revisão visual por screenshot.
Não copiar indiscriminadamente funções, dados fictícios, cálculos, gates, Day ou
progressão do protótipo: decisões consolidadas e regras atuais continuam vigentes.

## Critério para adequação visual

Aplicar a identidade e a estrutura aos recursos efetivamente implementados, mantendo
autorização de servidor e sem simular módulos futuros como prontos. A confirmação
OAuth precisa continuar explícita, legível e acessível; fidelidade não remove controles
necessários. Validar entrada, área aluno/admin, relatos e Google em desktop/mobile,
comparando capturas com a mesma referência publicada. Registrar divergências
deliberadas, acessibilidade, commit/snapshot e aceite de Arthur em C29/P18.

Nesta retomada foram registrados URL, fonte e diferenças. Nenhuma adequação visual
ou aceite de fidelidade foi alegado; T04 continua focada na prova Google em andamento.
