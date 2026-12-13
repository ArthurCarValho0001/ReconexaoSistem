# Atualização de segurança do .NET — 13/12/2026

Pendência encerrada: a [homologação de 10/12](HOMOLOGACAO_CLAUDE_2026_12_10.md) corrigiu os pacotes NuGet para 10.0.16, mas deixou pendente o runtime da máquina (ASP.NET Core 10.0.13) e o `global.json` (SDK 10.0.402).

## Aviso de segurança

- GHSA-47j5-f64q-w7xc / CVE-2026-136581: negação de serviço em ASP.NET Core Identity, moderado, publicado em 10/12/2026. Corrigido nos pacotes em 10/12 e no runtime pela versão 10.0.16.
- Os metadados oficiais (`https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json`, consultados em 13/12) indicam 10.0.16 (08/12/2026, `security: true`) como release, runtime e SDK (10.0.405) mais recentes da série 10. O CVE-2026-136581 consta da lista da 10.0.16. As versões 10.0.14 e 10.0.15 também trouxeram correções que a 10.0.13 instalada não tinha.

## Instalação

- Origem: `https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.405/dotnet-sdk-10.0.405-win-x64.exe`.
- SHA-512 igual ao publicado nos metadados; assinatura Authenticode válida, `CN=.NET, O=Microsoft Corporation`.
- Execução com elevação autorizada por Arthur (UAC confirmado), `/install /quiet /norestart`, código de saída 0. Nenhuma versão desinstalada e nenhuma configuração de segurança do Windows alterada.

| Componente | Antes | Depois |
|---|---|---|
| SDK | 10.0.402 | 10.0.402 e 10.0.405 |
| Microsoft.NETCore.App | 8.0.32, 10.0.13 | 8.0.32, 10.0.13, 10.0.16 |
| Microsoft.AspNetCore.App | 8.0.32, 10.0.13 | 8.0.32, 10.0.13, 10.0.16 |
| Microsoft.WindowsDesktop.App | 8.0.32, 10.0.13 | 8.0.32, 10.0.13, 10.0.16 |

## Alteração no repositório

Apenas `global.json`: SDK de 10.0.402 para 10.0.405, mantendo `rollForward: disable`. `dotnet --version` no repositório retorna 10.0.405. Pacotes, lockfiles e código sem alteração (`dotnet restore --locked-mode` passou).

## Verificações

| Verificação | Resultado |
|---|---|
| `dotnet restore Reconexao.slnx --locked-mode` e `dotnet build` | Sucesso, 0 avisos, 0 erros |
| Regressão .NET (`node scripts/local.mjs test`, PostgreSQL Test, após `migrate-test` e `test-entry-cleanup`) | 206/206 aprovados, 2 min 3 s, `local-data/test-results/net10016.trx` |
| `dotnet list package --vulnerable --include-transitive` (Api, IntegrationTests, E2EFixtures; nuget.org) | Nenhum pacote vulnerável |
| `npm audit` do frontend | 0 vulnerabilidades |
| Runtime carregado pela API Dev (`api-google`) | Módulos de `shared\Microsoft.NETCore.App\10.0.16` e `shared\Microsoft.AspNetCore.App\10.0.16` |
| Saúde | `https://localhost:5001/health/ready` 200; `https://localhost:5173` 200 |
| Google Forms real em Dev, admin logado (somente GET) | Estado `authorized` (16:47:46 UTC); três formulários `active`, sem erro, sincronizados automaticamente às 17:26 UTC pela API no runtime novo; nenhum erro de Console ou Network |
| Preservação do Dev (leitura `READ ONLY`, comparação com o backup de 10/12) | Respostas 4/4, revisões 4/4 e conclusão 1/1 idênticas; ledger de pontos vazio como antes; 3 contas mantidas |

O frontend não depende do .NET e não foi recompilado; o Vite continuou servindo normalmente.

## Pendências remanescentes

- Ambientes de homologação e produção, quando existirem, também precisam do runtime ASP.NET Core 10.0.16 ou superior.
- As decisões de negócio de 3FM, gateway de pagamento, renovação e vídeos não foram tratadas aqui.
