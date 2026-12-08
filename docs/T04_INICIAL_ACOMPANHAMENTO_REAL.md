# T04 — preparação da prova real de inicial e acompanhamento

Estado atual em 14/11/2026: instrumentos cadastrados e inicial real validado em
07/11, conforme [evidência](evidencias/T04_INICIAL_REAL.md). Acompanhamento real
aguarda **07/12/2026 01:27:46 Brasília**, com 3 obrigatórias mantidas por decisão
de Arthur. Não repetir cadastro/vínculo/envio inicial. O roteiro abaixo documenta
a preparação histórica; as etapas já concluídas não são pendências atuais.
Arthur aprovou manualmente **somente o incremento P03–P06**, não a T04 inteira.
Regras vigentes: D27–D30; não há aprovação de atraso/recorrência/pontos/Day.

## 1. Arquivos e configurações envolvidos

- `src/backend/Reconexao.Api/EntryPolicy.cs`: gate, metadados, abertura autorizada e
  `TimeProvider` (System em dev; fake exclusivamente nas fixtures Test).
- `GoogleFormsImporter.cs` / `GoogleActivityPolicy.cs`: identidade, completude,
  instante elegível, importação e conclusão única ancorada na revisão original.
- `GoogleIntegration.cs` / `GoogleModels.cs`: catálogo, tipos initial/followup,
  definição estável por atividade, versões e associação de respostas.
- `src/frontend/src/GooglePanel.tsx`: cadastro administrativo por tipo;
  `StudentEntryPanel.tsx`: inicial, gate e acompanhamento/data de liberação.
- `tests/Reconexao.IntegrationTests/EntryPolicyTests.cs`: fronteira com relógio
  controlado e calendário; sem modificar relógio da máquina ou datas do dev.

Reutilizar a instalação atual: UI `https://localhost:5173/`, API
`https://localhost:5001`, grant Forms readonly da proprietária, vínculo A já
confirmado e keyring privado existente. Nenhuma nova API, credencial, callback,
escopo ou endpoint público é necessário. Não refazer OAuth nem trocar vínculos.
Segredos continuam somente na configuração local ignorada; não enviar valores.
Nenhuma migração/código novo é necessário nesta preparação.

## 2. Instrumentos separados, sem alterar a prova atual

| Nome Google da prova | ActivityId local | Tipo | Versão |
|---|---|---|---|
| Reconexao - T04 Inicial (teste) | t04-inicial-real | initial | 1 |
| Reconexao - T04 Acompanhamento 01 (teste) | t04-acompanhamento-real-01 | followup | 1 |

São **dois novos Form IDs**, diferentes um do outro e do formulário original
t04-forms-prova. Não renomear, recategorizar, editar ou excluir o original.
Ambos terão conteúdo fictício de teste, não definição do questionário definitivo
ou 3FM. Acompanhamento é atividade própria; não se cria uma série recorrente.

Preflight dev somente leitura: proprietário autorizado; único catálogo existente
t04-forms-prova/proof/v1/active; zero definições iniciais/conclusões, dois vínculos,
três importações/três revisões. ActivityIds propostos ainda livres. Manifesto de
preparação local tem Form IDs/URLs vazios, sem registro fictício no banco.

## 3. Único roteiro de Arthur no Google

1. Entre no [Google Forms](https://forms.google.com/) como proprietária de teste.
   Não modificar projeto OAuth, contas ou grants.
2. Crie dois Forms novos com os nomes da tabela. Pode copiar somente a estrutura
   para um **novo arquivo**, nunca reutilizar/editar o original. Confira zero
   respostas nas cópias antes de continuar.
3. Para esta prova, em cada Form: cinco perguntas fictícias simples de resposta
   curta, todas obrigatórias. Sem grades, upload, seções condicionais ou ramificações.
   Não usar modo teste/quiz, pontuação, gabarito ou liberação de notas.
4. Configure em ambos: coleta de e-mail **Verificados**; edição após envio
   **desabilitada**; resumo público **desabilitado**; recibos/cópia por e-mail
   **desabilitados**; limite de uma resposta **desabilitado apenas nesta prova**.
   Mesmo permitindo tecnicamente mais de um envio, não enviar extras sem orientação.
5. Publique para as contas de teste A e B, conferindo acesso das contas
   conta Google A e
   conta Google B. Sem limite de data/quantidade ou regra Day.
6. **Não enviar respostas ainda.** Devolva por texto, para cada nome:
   **ID da URL de edição**, **link de resposta**, confirmação das configurações
   acima e de **zero respostas**. Não enviar senha, token, códigos ou URL OAuth.

O cadastro deve preceder o primeiro envio elegível. O agente conferirá a estrutura
pela Forms API com a autorização existente e cadastrará no dev os dois registros
da tabela com `operatorConfirmed=true` após sua conferência manual. É o endpoint
existente `POST /api/admin/google/forms/catalog`, sessão admin/CSRF normal; a tela
admin também oferece os tipos Inicial/Acompanhamento. Não usar kind=proof nestes
instrumentos nem cadastrar um ID arbitrário. Se faltar acesso/VERIFIED ou houver
conflito de ID/tipo/atividade, parar sem alterar o Google ou substituir dados.

## 4. Execução real depois do cadastro confirmado

1. Agente confirma que A continua vinculado e sem conclusão inicial; `/entry`
   mostra initial_required e acompanhamento indisponível, sem URL antecipada.
2. Arthur entra localmente como `aluno.a@example.test`, abre **Abrir questionário
   inicial**, confere a conta Google A e envia **UMA**
   resposta fictícia completa. Informa apenas conclusão do envio.
3. Agente consulta/importa: resposta exclusiva A, tipo/atividade/versão corretos,
   obrigatórias completas, instante posterior a cadastro/vínculo; uma conclusão
   inicial, gate liberado. Reprocessa sem duplicar ou substituir o fato aceito.
4. Agente registra o marco real: `envio válido em Brasília +30 dias de calendário`,
   preservando hora local. Antes do marco: acompanhamento indisponível no Reconexão,
   `/open`403 followup_not_available e URL ausente no DTO.
5. **Na data/hora real calculada**, Arthur abre o acompanhamento pela aplicação e
   envia UMA resposta completa na mesma conta A. Agente comprova disponibilidade,
   envio elegível, atividade distinta, conclusão única e ausência de duplicação.
   Não antecipar o marco por datas artificiais no dev ou relógio da máquina.

Não enviar antecipadamente pelo link direto para tentar contornar o prazo. Google
pode exibir o Form compartilhado antes do marco; a disponibilidade e elegibilidade
aqui são controladas pelo Reconexão, e o servidor rejeita conclusão de envio
antecipado mesmo importado depois. Isso não é promessa de bloqueio externo Day.

## 5. Critérios de aceite e distinção de evidências

| Critério | Prova requerida |
|---|---|
| Preservação | Prova original, A/B/vínculos e revisões antigos intactos; B antiga unlinked/autor nulo; nenhum benefício retroativo |
| Inicial | Cadastro e vínculo precedem envio; VERIFIED/versão/completude corretos; importação real exclusiva A cria uma conclusão e libera gate |
| Antes do marco | Ausência de URL e `/open` negado; eventual envio antecipado não conclui por ter sido importado tarde |
| No marco e depois | Disponibilidade a partir da fronteira calculada por calendário Brasília, com hora local preservada; sem exigência de 720h fixas |
| Reprocessamento | Mesma origem/revisão/conclusão, sem novas linhas ou substituição automática; extras preservadas |
| Limites | Sem consulta própria/edição, pontuação, conciliação, regra de atraso ou recorrência inventada |

**Teste com relógio controlado já executado no banco descartável:** TimeProvider
da Factory Test antes da fronteira e exatamente nela; API indisponível/disponível
conforme o marco. Fixture de envio anterior continua inelegível; envio no marco
é aceito. Casos históricos provam mesmo horário local com durações de719/721h;
hoje um caso também coincide com720h, sem tornar720h a regra. Horários locais
ambíguos/inválidos ficam isolados em P24. Nenhum relógio do sistema foi alterado.

Essa simulação **não é a prova Google nem uma espera real de 30 dias**. Prova
positiva Google após o marco ficará pendente até o calendário real alcançá-lo;
não manipular datas, criar conclusão fictícia ou reclassificar a prova para acelerar.
Enquanto isso, inicial real e negativa de abertura antecipada podem ser validados
assim que os instrumentos forem cadastrados. Não altera P23 (atraso/recorrência).

## Próximo passo concreto

Manter o dev e seus dados; acompanhar o marco de 07/12/2026 01:27:46 Brasília.
Somente a partir dele realizar o envio humano do acompanhamento pelo botão da
plataforma e comprovar importação/conclusão/idempotência. Não alterar datas para
antecipar essa prova. C12 real e Day seguem roteiros separados, com autorização
específica para mudanças/envios Google. [Consolidação atual](T04_CRITERIOS_CONSOLIDADOS.md).
