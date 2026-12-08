# Catálogo, ativação e fila de notificações

O administrador pode associar exercícios a módulos e aulas. A abertura pelo aluno considera publicação, nível e acesso. A importação de respostas consulta a visibilidade na data da submissão. O diretório administrativo permite localizar o aluno e consultar turmas e situação de acesso.

No fluxo de compra inicial, a confirmação verificada registra o convite na fila persistente. A reemissão invalida o convite anterior. A ativação concede o acesso à nova conta. A integração comercial externa, a conciliação de uma conta já existente e as decisões pendentes de renovação continuam abertas. O adaptador local de e-mail captura mensagens fictícias.

Em Development, o administrador pode enviar PDF para material em rascunho e MP4 para vídeo cadastrado em aula ou gravação. O MP4 fica na pasta privada configurada e o primeiro envio concluído ocupa o registro. O painel de reuniões permite ajustar a janela da gravação.

O endpoint administrativo de upload de vídeo recebe o arquivo diretamente no corpo de `POST /api/admin/videos/{id}/file`, com tipo `video/mp4` e token CSRF. Retorna 204 ao salvar, 400 para cabeçalho inválido, 404 para registro inexistente, 409 para arquivo já presente, 413 por excesso de tamanho e 415 para tipo incompatível. O limite local padrão é 256 MiB. A verificação do cabeçalho não avalia a reprodução ou a duração da mídia.

As evidências locais de compilação, testes isolados e navegador com respostas simuladas deixam pendentes a aplicação das migrations em Test, a execução da suíte em PostgreSQL, o Playwright com API real e o ensaio de restauração.

## Revisão de uploads, fila e compras em 07/12/2026

PDF e MP4 são gravados por blocos de 81.920 bytes. O servidor confere o comprimento quando declarado e usa nomes derivados de GUIDs. Uma transferência curta é recusada antes da publicação. Cancelamento ou erro tratado remove o temporário. Encerramento abrupto do processo ainda pode deixar um arquivo temporário. O limite de 256 MiB é uma configuração técnica provisória de Development.

O teste HTTP em memória cobriu leitura anônima negada inclusive com Range e cache no-store. O teste isolado do resultado de mídia retornou 206 com os bytes solicitados e 416 para intervalo inválido. A verificação da assinatura e os testes com bytes fictícios não demonstram decodificação nem reprodução de uma gravação real.

A consulta administrativa de notificações mostra até vinte novas tentativas, com tipo, quantidade de tentativas realizadas e horário previsto. A consulta de pagamentos indica compra inicial confirmada com e-mail já cadastrado e sem concessão vinculada. Esse indicador permite identificar a pendência P09 e não modifica compras ou contas.

A continuidade integrada exige uma sessão com acesso autorizado ao Docker e PostgreSQL Test, VSTest e loopback. Retomar pela aplicação das migrations em Test, pelo teste focal de vigência, suíte completa, Playwright com API real e restauração. Conferir o checkpoint antes de organizar commits em uma sessão com escrita em .git.
