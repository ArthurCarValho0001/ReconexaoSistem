using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

[assembly: HostingStartup(typeof(Reconexao.IntegrationTests.HttpAuditStartup))]

namespace Reconexao.IntegrationTests;

// Opt-in pela variável ASPNETCORE_HOSTINGSTARTUPASSEMBLIES do testhost.
public sealed class HttpAuditStartup : IHostingStartup
{
    public void Configure(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, RouteAuditFilter>());

    private sealed class RouteAuditFilter : IStartupFilter
    {
        private static readonly object FileLock = new();
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            var file = Environment.GetEnvironmentVariable("RECONEXAO_TEST_HTTP_AUDIT");
            if (!string.IsNullOrWhiteSpace(file))
            {
                app.Use(async (context, continuation) =>
                {
                    await continuation();
                    if (context.GetEndpoint() is RouteEndpoint endpoint)
                    {
                        var profile = context.User.IsInRole("admin") ? "admin" : context.User.IsInRole("aluno") ? "aluno" : "anon";
                        lock (FileLock)
                            File.AppendAllText(file, $"{context.Request.Method}\t{endpoint.RoutePattern.RawText}\t{profile}\t{context.Response.StatusCode}\n");
                    }
                });
            }
            next(app);
        };
    }
}
