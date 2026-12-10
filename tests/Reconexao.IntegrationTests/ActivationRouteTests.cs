using System.Net;
using System.Net.Http.Json;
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

    private sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test");
            builder.ConfigureServices(services => services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider()));
            builder.UseSetting("ConnectionStrings:Database", "Host=127.0.0.1;Port=55433;Database=reconexao_test;Username=reconexao_test_app");
            builder.ConfigureLogging(logging => logging.ClearProviders());
        }
    }

    [Fact]
    public async Task EveryEndpointOutsideThePublicContractRequiresAuthorization()
    {
        await using var factory = new Factory();
        using var client = factory.CreateClient();
        var publicRoutes = new HashSet<string>(StringComparer.Ordinal)
        {
            "GET /health/live", "GET /health/ready", "GET /api/foundation", "GET /api/auth/csrf", "POST /api/auth/login",
            "POST /api/auth/forgot-password", "POST /api/auth/reset-password", "POST /api/auth/activate",
            "GET /api/google/link/callback", "GET /api/admin/google/forms/callback"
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
