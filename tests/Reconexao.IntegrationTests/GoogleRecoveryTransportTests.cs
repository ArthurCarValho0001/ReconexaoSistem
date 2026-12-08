using System.Net;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class GoogleRecoveryTransportTests
{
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
