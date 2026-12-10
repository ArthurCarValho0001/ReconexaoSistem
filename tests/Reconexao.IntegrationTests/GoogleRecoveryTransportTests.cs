using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class GoogleRecoveryTransportTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GoogleClientRejectsOversizedResponseDuringBuffering(bool declaresLength)
    {
        var builder = WebApplication.CreateBuilder();
        builder.AddGoogleIntegration();
        builder.Services.AddHttpClient("Google").ConfigurePrimaryHttpMessageHandler(() => new OversizedResponseHandler(declaresLength));
        await using var app = builder.Build();
        var transport = app.Services.GetRequiredService<IGoogleTransport>();
        var error = await Assert.ThrowsAsync<GoogleIntegrationException>(() =>
            transport.Get("/v1/forms/FICTICIO", "FICTICIO", CancellationToken.None));
        Assert.Equal("response_too_large", error.Code);
    }

    private sealed class OversizedResponseHandler(bool declaresLength) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new OversizedContent() };
            if (declaresLength) response.Content.Headers.ContentLength = 8 * 1024 * 1024 + 1;
            return Task.FromResult(response);
        }
    }

    private sealed class OversizedContent : HttpContent
    {
        protected override bool TryComputeLength(out long length) { length = 0; return false; }

        protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            var chunk = new byte[64 * 1024];
            for (var i = 0; i < 128; i++) await stream.WriteAsync(chunk);
            stream.WriteByte(0);
        }
    }

    [Theory]
    [InlineData(429, "quota_exceeded", 4)]
    [InlineData(503, "provider_unavailable", 4)]
    [InlineData(401, "reauthorization_required", 1)]
    [InlineData(403, "access_denied", 1)]
    public async Task RemainingHttpErrorsHaveBoundedAttemptsAndSanitizedCodes(int status, string code, int attempts)
    {
        using var handler = new FailureHandler((HttpStatusCode)status);
        var error = await Assert.ThrowsAsync<GoogleIntegrationException>(() => new GoogleTransport(new Factory(handler)).Get("/v1/forms/FICTICIO/responses", "FICTICIO_ACCESS", CancellationToken.None));
        Assert.Equal(code, error.Code); Assert.Equal(attempts, handler.Calls);
    }

    [Fact]
    public async Task RemainingRefreshInvalidGrantRequiresHumanAuthorizationWithoutRetryLoop()
    {
        using var handler = new FailureHandler(HttpStatusCode.BadRequest);
        var error = await Assert.ThrowsAsync<GoogleIntegrationException>(() => new GoogleTransport(new Factory(handler)).Refresh(
            new("FICTICIO_CLIENT", "FICTICIO_SECRET", "https://localhost/callback"),
            new("FICTICIO_ACCESS", "FICTICIO_REFRESH", DateTimeOffset.UtcNow, "FICTICIO_SUBJECT", "ficticio@gmail.com"), CancellationToken.None));
        Assert.Equal("reauthorization_required", error.Code); Assert.Equal(1, handler.Calls);
    }

    private sealed class Factory(FailureHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
    private sealed class FailureHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++; return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("{\"error\":\"invalid_grant\"}") });
        }
    }
}
