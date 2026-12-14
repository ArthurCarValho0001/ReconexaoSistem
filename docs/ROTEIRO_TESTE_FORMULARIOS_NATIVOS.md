# Roteiro de testes pessoais — gerenciador nativo de formulários

Versão: main `c041c28` (PRs #13 e #14), 14/12/2026. Roteiro para Arthur percorrer pessoalmente. Use somente dados fictícios.

## Onde testar

| Ambiente | Endereço | Para quê | Senha das contas |
|---|---|---|---|
| **Testes (recomendado)** | https://localhost:5193 | Todo o roteiro, inclusive publicar, responder e pontuar. Banco temporário isolado no cluster Test; pode ser descartado sem afetar nada. Permite publicar instrumentos marcados como sintéticos. | `local-data/auth-test.json` |
| Development | https://localhost:5173 | Conferir a versão atual sobre os dados persistentes. Publicação de instrumento sintético é recusada de propósito. O que for publicado ou respondido aqui fica gravado no Dev. | `local-data/auth-dev.json` |

- Contas: `admin@example.test` (administrador), `aluno.a@example.test` e `aluno.b@example.test` (alunos; no Dev existem as mesmas contas).
- Os arquivos de senha estão em `C:\Users\Arthur\Documents\GitHub\ReconexaoSistem-Claude\local-data\`. As senhas não são exibidas em documentos.
- Um novo login encerra a sessão anterior da mesma conta (D20). Para testar admin e aluno ao mesmo tempo, use navegadores ou perfis diferentes, ou uma janela anônima.
- O ambiente de testes já vem com acesso vigente concedido a A e B, um módulo publicado no Reconexão I, outro no Reconexão II e um rascunho “3FM de teste (sintético)” completo (40 perguntas, 5 dimensões, 4 pilares, 4 itens invertidos), pronto para publicar.
- A instância antiga do Codex (5011/5183) continua aberta, mas roda o código anterior ao PR #14. Para os testes, use as portas acima.

## 1. Administrador — editor

1. Entre como admin → **Formulários** → **Criar formulário**. Escolha **Exercício**, informe um identificador (ex.: `teste-exercicio-1`), título e descrição, e marque “Instrumento sintético”.
2. Adicione seis perguntas, uma de cada tipo: texto curto, texto longo, escolha única, múltipla seleção, sim ou não, escala numérica.
   - Nas perguntas de escolha, adicione três alternativas, use **Descer alternativa** e **Remover alternativa**.
   - Desmarque “Resposta obrigatória” em uma pergunta (só é permitido em Exercício).
   - Use **Subir/Descer pergunta**.
   - **Esperado:** a ordem exibida muda imediatamente e é mantida ao salvar e reabrir.
3. Na escala, coloque mínimo 5 e máximo 1 e clique **Salvar rascunho**. **Esperado:** mensagem pedindo mínimo menor que máximo. Corrija e salve: “Rascunho salvo.”
4. **Pré-visualizar e simular**: clique **Simular preenchimento** com campos vazios. **Esperado:** pede as obrigatórias. Preencha e simule de novo. **Esperado:** “Simulação validada. Nenhuma resposta oficial ou ponto foi gerado.”
5. **Validar e publicar.** **Esperado:** “Formulário publicado.” e os campos ficam bloqueados (“Esta versão está preservada”).
6. **Criar nova versão.** **Esperado:** abre a Versão 2 como rascunho, com o mesmo conteúdo. **Duplicar como rascunho** cria outra atividade (identificador com `-copy-`). Na lista, cada cartão mostra “Atividade: …”.
7. Em uma versão publicada, **Arquivar versão**. **Esperado:** “Formulário arquivado.”
8. Crie e publique também:
   - **Questionário inicial**: uma ou duas perguntas.
   - **Acompanhamento**: uma pergunta.
   - **Reconexão Day**: data de hoje. Tente publicar com 4 perguntas (**esperado:** “O Day exige exatamente cinco perguntas”), depois com 5.
   - **Exercício vinculado** a “Módulo de teste — Reconexão I”.
   - **Exercício vinculado** a “Módulo de teste — Reconexão II”.
   - **Exercício agendado**, com “Disponível a partir de” em data futura.
9. Tente **Duplicar** o questionário inicial. **Esperado:** “O questionário inicial é único. Para alterar o conteúdo, use ‘Criar nova versão’.”
10. Abra o rascunho **3FM de teste (sintético)**. Confira dimensões, pilar, peso, inversão e valores 0–4. Crie uma devolutiva personalizada (destino Fé, faixa Plenitude). Em **Pré-visualizar e simular**, marque todas como “Sempre” e simule. **Esperado:** radar, barras, resultado geral e devolutivas, sem gerar resposta oficial. Depois **Validar e publicar**.
11. Teste a validação do 3FM: em uma nova versão, remova uma pergunta ou deixe uma sem dimensão e tente publicar. **Esperado:** publicação recusada com explicação.

## 2. Aluno A — fluxo completo

1. Entre como `aluno.a`. **Esperado:** a Home mostra o questionário inicial obrigatório; Conteúdos e as demais áreas do aluno ficam bloqueados.
2. **Responder inicial no Reconexão**: preencha uma resposta e aguarde “Rascunho salvo.”. Abra outro navegador, entre com A e abra o inicial. **Esperado:** a resposta salva está lá; o primeiro navegador perde a sessão (D20).
3. **Revisar envio definitivo** → **Confirmar envio definitivo**. **Esperado:** “Formulário concluído” e “Conclusão registrada: +10 pontos de progressão.” A área liberada.
4. Reabra o inicial em **Formulários**. **Esperado:** “Concluído / Ver conclusão”, sem campos editáveis e sem as respostas.
5. **Acompanhamento:** aparece como indisponível, com o motivo “disponível 30 dias após o envio do questionário inicial”.
6. **Reconexão Day:** responda as 5 perguntas e envie. **Esperado:** +10. Ele não aparece em outra data.
7. **Conteúdos → Módulo de teste — Reconexão I → Responder exercício no Reconexão:** responda e envie. **Esperado:** +10. O módulo e o exercício do Reconexão II **não** aparecem, nem em Conteúdos nem em Formulários.
8. **Exercício agendado:** aparece indisponível “fora do período de disponibilidade”.
9. **3FM de teste:** percorra as 8 etapas (5 perguntas por etapa), recarregue a página no meio. **Esperado:** retoma do rascunho. Envie. **Esperado:** resultado geral, radar dos pilares, barras, destaques e oportunidades (ou “em equilíbrio” se todos forem iguais), dimensões e devolutivas, sem linguagem clínica.
10. **Formulários → Meus resultados 3FM**: o histórico mostra somente os resultados de A.
11. Repita os passos de 1 a 9 no celular (ou na largura de 390 px do navegador). **Esperado:** sem rolagem horizontal, botões alcançáveis.

## 3. Aluno B — ausência, arquivamento e versões

1. Entre como `aluno.b`, conclua o inicial e **não** responda o Day. **Esperado:** Conteúdos e exercícios continuam liberados (o Day não bloqueia por ausência).
2. Abra o exercício do módulo I, digite uma resposta e saia **sem enviar**. Como admin, **arquive** essa versão. Volte como B e tente enviar. **Esperado:** “Este formulário foi despublicado ou arquivado e não aceita novos envios.” A conclusão de A continua registrada.
3. Como admin, publique uma nova versão de um exercício que B já começou. **Esperado:** B continua na versão que iniciou; depois de enviar, a outra versão da mesma atividade não pontua de novo.
4. 3FM de B com respostas diferentes das de A. **Esperado:** resultados distintos, e A não vê os de B.

## 4. Administrador — respostas e exportação

1. Abra uma versão publicada → **Consultar respostas**. **Esperado:** e-mail, data/hora de Brasília e respostas legíveis (Sim/Não, rótulos das alternativas). No 3FM, o resultado completo de cada aluno.
2. **Exportar CSV** e abra no Excel. **Esperado:** acentos corretos. Uma resposta que comece com `=`, `+`, `-` ou `@` aparece como texto (prefixo `'`), sem executar fórmula.

## 5. Pontuação e progressão

1. Em **Visão geral/Pontos**, confira que cada conclusão vale +10 e que reenvios não somam.
2. O Reconexão II abre com 200 pontos. No ambiente de testes, crie vários exercícios curtos e conclua-os com A até 200. **Esperado:** “Módulo de teste — Reconexão II” e seu exercício aparecem.
3. O acompanhamento de 30 dias e o 3FM real dependem de tempo e do instrumento oficial. A fronteira exata dos 30 dias está coberta por testes automatizados; na homologação foi verificada ajustando datas só no banco temporário.

## O que não deve acontecer em nenhum momento

- Pedido de conta Google, redirecionamento para Google Forms ou menu de vínculo.
- Pontos por abrir, simular ou salvar rascunho.
- Edição de resposta já enviada ou de versão publicada.
- Aluno vendo respostas de outro aluno.

## Registro

Anote cada passo como PASSOU/FALHOU, com a data e o ambiente, e envie as falhas com uma captura da tela. O aceite formal é seu. C23/C24 (3FM oficial) continuam sem aceite até o instrumento oficial ser recebido e homologado.
