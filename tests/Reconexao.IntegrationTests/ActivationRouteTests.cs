using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class ActivationRouteTests
{
    private static readonly HashSet<string> NativeRoutes =
    [
        "GET /api/admin/native-forms", "POST /api/admin/native-forms", "GET /api/admin/native-forms/{id:guid}",
        "POST /api/admin/native-forms/{id:guid}/save", "POST /api/admin/native-forms/{id:guid}/publish",
        "POST /api/admin/native-forms/{id:guid}/archive", "POST /api/admin/native-forms/{id:guid}/duplicate",
        "POST /api/admin/native-forms/{id:guid}/new-version", "POST /api/admin/native-forms/{id:guid}/delete",
        "POST /api/admin/native-forms/{id:guid}/simulate", "GET /api/admin/native-forms/{id:guid}/responses",
        "GET /api/admin/native-forms/{id:guid}/export", "GET /api/student/native-forms",
        "GET /api/student/native-forms/results", "GET /api/student/native-forms/{id:guid}",
        "POST /api/student/native-forms/{id:guid}/draft", "POST /api/student/native-forms/{id:guid}/submit"
    ];
    [Fact]
    public async Task MediaRespondsWithRequestedBytesAndRejectsUnsatisfiableRange()
    {
        var folder = Directory.CreateTempSubdirectory();
        var path = Path.Combine(folder.FullName, "fixture.mp4");
        try
        {
            byte[] bytes = Enumerable.Range(0, 64).Select(value => (byte)value).ToArray();
            await File.WriteAllBytesAsync(path, bytes);
            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseTestServer();
            await using var app = builder.Build();
            app.MapGet("/media", () => Reconexao.Api.LearningVideos.MediaResponse(path));
            await app.StartAsync();
            using var client = app.GetTestClient();
            using var range = new HttpRequestMessage(HttpMethod.Get, "/media");
            range.Headers.Range = new(8, 23);
            using var partial = await client.SendAsync(range);
            Assert.Equal(HttpStatusCode.PartialContent, partial.StatusCode);
            Assert.Equal("bytes 8-23/64", partial.Content.Headers.ContentRange?.ToString());
            Assert.Equal(bytes[8..24], await partial.Content.ReadAsByteArrayAsync());
            using var invalid = new HttpRequestMessage(HttpMethod.Get, "/media");
            invalid.Headers.Range = new(64, null);
            using var rejected = await client.SendAsync(invalid);
            Assert.Equal(HttpStatusCode.RequestedRangeNotSatisfiable, rejected.StatusCode);
        }
        finally { folder.Delete(true); }
    }

    private sealed class Factory(string environment = "Test") : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Google:Enabled", "true"); builder.UseSetting("Google:FormsEnabled", "true");
            builder.UseSetting("Auth:KeysPath", Path.GetTempPath());
            builder.ConfigureServices(services => services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider()));
            builder.UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=55433;Database=reconexao_test;Username=reconexao_test_app");
            builder.ConfigureLogging(logging => logging.ClearProviders());
        }
    }

    [Fact]
    public async Task LocalUploadRoutesFollowEnvironmentContract()
    {
        static async Task<HashSet<string>> Registered(string environment)
        {
            await using var factory = new Factory(environment);
            using var client = factory.CreateClient();
            return factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
                .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                    .Select(method => method + " " + endpoint.RoutePattern.RawText!.TrimEnd('/'))).ToHashSet();
        }
        var dev = await Registered("Development");
        var test = await Registered("Test");
        var prod = await Registered("Production");
        Assert.Equal(58 + NativeRoutes.Count, dev.Count);
        Assert.Equal(NativeRoutes.Order(), dev.Where(route => route.Contains("/native-forms")).Order());
        Assert.True(prod.IsSubsetOf(test) && test.IsSubsetOf(dev));
        Assert.Equal(["POST /api/admin/videos/{id:guid}/availability", "POST /api/admin/videos/{id:guid}/file"], dev.Except(test).Order());
        Assert.Equal(["POST /api/admin/catalog/materials/{id:guid}/file"], test.Except(prod));
    }

    [Fact]
    public async Task RemovedExternalFormsEndpointsAreNotRegisteredInAnyEnvironment()
    {
        foreach (var environment in new[] { "Test", "Development", "Production" })
        {
            await using var factory = new Factory(environment); using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
            Assert.Equal("alive", (await client.GetFromJsonAsync<JsonElement>("/health/live")).GetProperty("status").GetString());
            foreach (var route in new[] { "/api/google/link", "/api/google/link/start", "/api/google/link/callback", "/api/google/attempts/" + Guid.NewGuid(), "/api/admin/google/forms/start", "/api/admin/google/forms/callback", "/api/admin/google/forms/catalog", "/api/admin/google/forms/revoke", "/api/student/forms/" + Guid.NewGuid() + "/open" })
            {
                Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(route)).StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(route, new { })).StatusCode);
            }
            Assert.DoesNotContain(typeof(Program).Assembly.GetTypes(), x => x.Name is "GoogleTransport" or "GoogleFormsWorker" or "GoogleFormsImporter" or "GoogleVault");
            Assert.DoesNotContain(factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>(), x => x.RoutePattern.RawText!.Contains("/google/"));
        }
    }

    [Fact]
    public async Task DevelopmentRoutesApplyTheExpectedRolePolicy()
    {
        await using var factory = new Factory("Development");
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>();
        var authorization = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        var checks = 0;
        foreach (var endpoint in endpoints)
        {
            var policy = await AuthorizationPolicy.CombineAsync(provider, endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(),
                endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>());
            if (policy is null) continue;
            var path = endpoint.RoutePattern.RawText!;
            var both = path.StartsWith("/api/auth/");
            foreach (var role in new[] { "admin", "aluno" })
            {
                var identity = new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "unit-test");
                var result = await authorization.AuthorizeAsync(new ClaimsPrincipal(identity), endpoint, policy);
                var allowed = both || (path.StartsWith("/api/admin/") ? role == "admin" : role == "aluno");
                Assert.True(result.Succeeded == allowed, role + " " + endpoint.DisplayName);
            }
            checks++;
        }
        Assert.Equal(50 + NativeRoutes.Count, checks);
    }

    [Fact]
    public async Task EveryEndpointOutsideThePublicContractRequiresAuthorization()
    {
        await using var factory = new Factory();
        using var client = factory.CreateClient();
        var publicRoutes = new HashSet<string>(StringComparer.Ordinal)
        {
            "GET /health/live", "GET /health/ready", "GET /api/foundation", "GET /api/auth/csrf", "POST /api/auth/login",
            "POST /api/auth/forgot-password", "POST /api/auth/reset-password", "POST /api/auth/activate"
        };
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        var actualPublic = endpoints.Where(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is null ||
                endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .SelectMany(endpoint => endpoint.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                .Select(method => method + " " + endpoint.RoutePattern.RawText)).ToHashSet();
        Assert.Equal(publicRoutes.Order(), actualPublic.Order());
    }

    [Fact]
    public async Task AnonymousRoutesEnforceSessionAndActivationValidatesCsrfBeforeToken()
    {
        await using var factory = new Factory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var resourceId = Guid.NewGuid();
        foreach (var route in new[] { "/api/admin/students", "/api/admin/notifications", "/api/student/catalog",
            $"/api/student/videos/{resourceId}/media", $"/api/student/catalog/materials/{resourceId}/download" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(route)).StatusCode);
        using var range = new HttpRequestMessage(HttpMethod.Get, $"/api/student/videos/{resourceId}/media");
        range.Headers.Range = new(0, 15);
        using var privateRange = await client.SendAsync(range);
        Assert.Equal(HttpStatusCode.Unauthorized, privateRange.StatusCode);
        Assert.True(privateRange.Headers.CacheControl?.NoStore);
        using var upload = await client.PostAsync($"/api/admin/catalog/materials/{resourceId}/file", new ByteArrayContent([]));
        Assert.Equal(HttpStatusCode.Unauthorized, upload.StatusCode);
        var input = new { code = "fixture", password = "Ficticia-Rota1!" };
        using var noToken = await client.PostAsJsonAsync("/api/auth/activate", input);
        Assert.Equal(HttpStatusCode.BadRequest, noToken.StatusCode);
        Assert.Equal("csrf_invalid", (await noToken.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        var csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/auth/activate") { Content = JsonContent.Create(input) };
        message.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString());
        using var invalid = await client.SendAsync(message);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("invalid_activation", (await invalid.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
    }
}
