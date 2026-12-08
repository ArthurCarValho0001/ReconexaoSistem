using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class GoogleTransportTests
{
    [Theory]
    [InlineData("signature")]
    [InlineData("audience")]
    [InlineData("nonce")]
    [InlineData("expired")]
    [InlineData("unverified")]
    [InlineData("issuer")]
    [InlineData("external_email")]
    [InlineData("scope")]
    public async Task SignedOidcRejectsInvalidClaimsSignatureAndOwnerScopes(string error)
    {
        using var keys = RSA.Create(2048); using var wrongKey = RSA.Create(2048);
        using var handler = new Handler(keys, error == "signature" ? wrongKey : keys, error);
        var transport = new GoogleTransport(new Factory(handler));
        await Assert.ThrowsAsync<GoogleIntegrationException>(() => transport.Exchange(new("FICTICIO_CLIENT", "FICTICIO_SECRET", "https://localhost/callback"), "FICTICIO_CODE", "FICTICIO_VERIFIER", "FICTICIO_NONCE", "owner", CancellationToken.None));
    }

    [Fact]
    public async Task ValidSignedOidcUsesCachedJwksAndStudentRetainsNoTokens()
    {
        using var keys = RSA.Create(2048); using var handler = new Handler(keys, keys, "");
        var transport = new GoogleTransport(new Factory(handler));
        var client = new GoogleClient("FICTICIO_CLIENT", "FICTICIO_SECRET", "https://localhost/callback");
        var link = await transport.Exchange(client, "FICTICIO_CODE", "FICTICIO_VERIFIER", "FICTICIO_NONCE", "link", CancellationToken.None);
        Assert.Null(link.Tokens); Assert.Equal("FICTICIO_SUBJECT", link.Subject);
        var owner = await transport.Exchange(client, "FICTICIO_CODE", "FICTICIO_VERIFIER", "FICTICIO_NONCE", "owner", CancellationToken.None);
        Assert.NotNull(owner.Tokens); Assert.Equal(1, handler.JwksCalls);
        Assert.DoesNotContain(handler.RequestedUris, x => x.Contains("FICTICIO_SECRET", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("empty_access")]
    [InlineData("wrong_type")]
    [InlineData("bad_expiry")]
    [InlineData("scope")]
    public async Task RefreshRejectsInvalidTokenFields(string error)
    {
        using var keys = RSA.Create(2048); using var handler = new Handler(keys, keys, error);
        var transport = new GoogleTransport(new Factory(handler));
        await Assert.ThrowsAsync<GoogleIntegrationException>(() => transport.Refresh(new("FICTICIO_CLIENT", "FICTICIO_SECRET", "https://localhost/callback"), new("FICTICIO_OLD", "FICTICIO_REFRESH", DateTimeOffset.UtcNow, "FICTICIO_SUBJECT", "ficticio@gmail.com"), CancellationToken.None));
    }

    [Fact]
    public async Task RefreshPreservesRefreshTokenWhenProviderOmitsIt()
    {
        using var keys = RSA.Create(2048); using var handler = new Handler(keys, keys, ""); handler.OmitRefresh = true;
        var tokens = await new GoogleTransport(new Factory(handler)).Refresh(new("FICTICIO_CLIENT", "FICTICIO_SECRET", "https://localhost/callback"), new("FICTICIO_OLD", "FICTICIO_REFRESH", DateTimeOffset.UtcNow, "FICTICIO_SUBJECT", "ficticio@gmail.com"), CancellationToken.None);
        Assert.Equal("FICTICIO_REFRESH", tokens.RefreshToken); Assert.Equal("FICTICIO_ACCESS", tokens.AccessToken);
    }

    private sealed class Factory(Handler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
    private sealed class Handler(RSA publicKey, RSA signingKey, string error) : HttpMessageHandler
    {
        public bool OmitRefresh { get; set; }
        public int JwksCalls { get; private set; }
        public List<string> RequestedUris { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!.AbsoluteUri);
            object body;
            if (request.RequestUri.AbsolutePath.EndsWith("/certs", StringComparison.Ordinal))
            {
                JwksCalls++;
                var key = publicKey.ExportParameters(false);
                body = new { keys = new[] { new { kid = "FICTICIO_KID", kty = "RSA", n = WebEncoders.Base64UrlEncode(key.Modulus!), e = WebEncoders.Base64UrlEncode(key.Exponent!) } } };
            }
            else
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var header = WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "RS256", kid = "FICTICIO_KID" }));
                var payload = WebEncoders.Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new
                {
                    iss = error == "issuer" ? "https://attacker.invalid" : "https://accounts.google.com",
                    aud = error == "audience" ? "OTHER_CLIENT" : "FICTICIO_CLIENT", sub = "FICTICIO_SUBJECT", email = error == "external_email" ? "ficticio@example.test" : "ficticio@gmail.com",
                    email_verified = error != "unverified", exp = error == "expired" ? now - 60 : now + 3600, iat = now,
                    nonce = error == "nonce" ? "WRONG_NONCE" : "FICTICIO_NONCE"
                }));
                var signature = WebEncoders.Base64UrlEncode(signingKey.SignData(Encoding.ASCII.GetBytes(header + "." + payload), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
                var token = new Dictionary<string, object>
                {
                    ["id_token"] = header + "." + payload + "." + signature,
                    ["access_token"] = error == "empty_access" ? "" : "FICTICIO_ACCESS",
                    ["token_type"] = error == "wrong_type" ? "Other" : "Bearer", ["expires_in"] = error == "bad_expiry" ? -1 : 3600,
                    ["scope"] = error == "scope" ? "openid email" : $"openid email {GoogleTransport.BodyScope} {GoogleTransport.ResponsesScope}"
                };
                if (!OmitRefresh) token["refresh_token"] = "FICTICIO_REFRESH";
                body = token;
            }
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json") };
            response.Headers.CacheControl = new() { MaxAge = TimeSpan.FromHours(1) };
            return Task.FromResult(response);
        }
    }
}
