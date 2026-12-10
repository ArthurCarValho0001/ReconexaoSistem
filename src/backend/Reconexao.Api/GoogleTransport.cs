using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.WebUtilities;

namespace Reconexao.Api;

public sealed class GoogleIntegrationException(string code) : Exception("Integração Google indisponível.")
{
    public string Code { get; } = code;
}

public sealed record GoogleClient(string Id, string Secret, string RedirectUri);
public sealed record GoogleTokens(string AccessToken, string? RefreshToken, DateTimeOffset ExpiresAt, string Subject, string Email);
public sealed record GoogleCandidate(string Subject, string Email, GoogleTokens? Tokens);
public sealed record GoogleAttemptData(string Verifier, string Nonce, GoogleCandidate? Candidate = null);

public sealed class GoogleVault : IDisposable
{
    private readonly IDataProtectionProvider provider;
    private readonly IDisposable? disposable;
    public GoogleVault(IConfiguration config, IHostEnvironment environment)
    {
        if (!config.GetValue<bool>("Google:Enabled"))
        {
            provider = new EphemeralDataProtectionProvider();
            return;
        }
        if (!OperatingSystem.IsWindows()) throw new InvalidOperationException("Configure proteção de chaves Google para este ambiente antes de habilitar.");
        var path = config["Google:KeysPath"];
        if (string.IsNullOrWhiteSpace(path)) throw new InvalidOperationException("Configure diretório privado de chaves Google.");
        provider = DataProtectionProvider.Create(new DirectoryInfo(path), options =>
        {
            options.SetApplicationName("Reconexao.Google.T04");
            if (OperatingSystem.IsWindows()) options.ProtectKeysWithDpapi();
            else throw new InvalidOperationException("Proteção local Google exige Windows.");
        });
        disposable = provider as IDisposable;
    }
    public string Protect(string value, string purpose) => provider.CreateProtector(purpose).Protect(value);
    public string Unprotect(string value, string purpose) => provider.CreateProtector(purpose).Unprotect(value);
    public void Dispose() => disposable?.Dispose();
    public GoogleVault(IDataProtectionProvider testProvider) => provider = testProvider;
}

public interface IGoogleTransport
{
    Task<GoogleCandidate> Exchange(GoogleClient client, string code, string verifier, string nonce, string purpose, CancellationToken cancellation);
    Task<GoogleTokens> Refresh(GoogleClient client, GoogleTokens tokens, CancellationToken cancellation);
    Task<JsonElement> Get(string path, string token, CancellationToken cancellation);
    Task Revoke(string token, CancellationToken cancellation);
}

public sealed class GoogleTransport(IHttpClientFactory factory) : IGoogleTransport
{
    internal const int MaxResponseBytes = 8 * 1024 * 1024;
    private readonly SemaphoreSlim keyLock = new(1, 1);
    private JsonElement cachedKeys;
    private DateTimeOffset keysExpireAt;
    private DateTimeOffset keysFetchedAt;
    public const string BodyScope = "https://www.googleapis.com/auth/forms.body.readonly";
    public const string ResponsesScope = "https://www.googleapis.com/auth/forms.responses.readonly";

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request, CancellationToken cancellation)
    {
        using var client = factory.CreateClient("Google");
        try { return await client.SendAsync(request, cancellation); }
        catch (HttpRequestException exception) when (exception.HttpRequestError == HttpRequestError.ConfigurationLimitExceeded)
        { throw new GoogleIntegrationException("response_too_large"); }
    }

    public async Task<GoogleCandidate> Exchange(GoogleClient client, string code, string verifier, string nonce, string purpose, CancellationToken cancellation)
    {
        var json = await Post("https://oauth2.googleapis.com/token", new()
        {
            ["grant_type"] = "authorization_code", ["code"] = code, ["client_id"] = client.Id,
            ["client_secret"] = client.Secret, ["redirect_uri"] = client.RedirectUri, ["code_verifier"] = verifier
        }, cancellation);
        var idToken = String(json, "id_token");
        var identity = await ValidateToken(idToken, client.Id, nonce, cancellation);
        var scopes = String(json, "scope").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (purpose == "owner" && (!scopes.Contains(BodyScope) || !scopes.Contains(ResponsesScope))) throw new GoogleIntegrationException("scope_missing");
        var access = String(json, "access_token");
        if (String(json, "token_type") != "Bearer" || string.IsNullOrEmpty(access)) throw new GoogleIntegrationException("invalid_token");
        var refresh = json.TryGetProperty("refresh_token", out var refreshJson) ? refreshJson.GetString() : null;
        if (purpose == "owner" && string.IsNullOrWhiteSpace(refresh)) throw new GoogleIntegrationException("offline_consent_required");
        var expires = json.GetProperty("expires_in").GetInt32();
        if (expires is < 1 or > 86400) throw new GoogleIntegrationException("invalid_token");
        return new(identity.Subject, identity.Email, purpose == "owner"
            ? new(access, refresh, DateTimeOffset.UtcNow.AddSeconds(expires), identity.Subject, identity.Email) : null);
    }

    public async Task<GoogleTokens> Refresh(GoogleClient client, GoogleTokens tokens, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(tokens.RefreshToken)) throw new GoogleIntegrationException("reauthorization_required");
        var json = await Post("https://oauth2.googleapis.com/token", new()
        {
            ["grant_type"] = "refresh_token", ["refresh_token"] = tokens.RefreshToken,
            ["client_id"] = client.Id, ["client_secret"] = client.Secret
        }, cancellation);
        var access = String(json, "access_token");
        var expires = json.GetProperty("expires_in").GetInt32();
        if (string.IsNullOrWhiteSpace(access) || String(json, "token_type") != "Bearer" || expires is < 1 or > 86400) throw new GoogleIntegrationException("invalid_token");
        if (json.TryGetProperty("scope", out var scope))
        {
            var granted = scope.GetString()!.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!granted.Contains(BodyScope) || !granted.Contains(ResponsesScope)) throw new GoogleIntegrationException("scope_missing");
        }
        var refresh = String(json, "refresh_token");
        return tokens with { AccessToken = access, RefreshToken = string.IsNullOrWhiteSpace(refresh) ? tokens.RefreshToken : refresh, ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(expires) };
    }

    public async Task<JsonElement> Get(string path, string token, CancellationToken cancellation)
    {
        if (!path.StartsWith("/v1/forms/", StringComparison.Ordinal)) throw new GoogleIntegrationException("invalid_resource");
        for (var retry = 0; ; retry++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://forms.googleapis.com" + path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await Send(request, cancellation);
            if ((response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500) && retry < 3)
            {
                await Task.Delay(TimeSpan.FromMilliseconds((1 << retry) * 1000 + Random.Shared.Next(250)), cancellation);
                continue;
            }
            await EnsureSuccess(response, cancellation);
            return await Read(response, cancellation);
        }
    }

    public async Task Revoke(string token, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/revoke")
            { Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = token }) };
        using var response = await Send(request, cancellation);
        await EnsureSuccess(response, cancellation);
    }

    private async Task<JsonElement> Post(string uri, Dictionary<string, string> values, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new FormUrlEncodedContent(values) };
        using var response = await Send(request, cancellation);
        await EnsureSuccess(response, cancellation);
        return await Read(response, cancellation);
    }
    private static async Task EnsureSuccess(HttpResponseMessage response, CancellationToken cancellation)
    {
        if (response.IsSuccessStatusCode) return;
        var code = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "reauthorization_required",
            HttpStatusCode.Forbidden => "access_denied",
            HttpStatusCode.NotFound => "resource_unavailable",
            HttpStatusCode.TooManyRequests => "quota_exceeded",
            _ => "provider_unavailable"
        };
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            try { if (String(await Read(response, cancellation), "error") == "invalid_grant") code = "reauthorization_required"; }
            catch (JsonException) { }
        }
        throw new GoogleIntegrationException(code);
    }
    private static async Task<JsonElement> Read(HttpResponseMessage response, CancellationToken cancellation)
    {
        if (response.Content.Headers.ContentLength > MaxResponseBytes) throw new GoogleIntegrationException("response_too_large");
        var content = await response.Content.ReadAsByteArrayAsync(cancellation);
        if (content.Length > MaxResponseBytes) throw new GoogleIntegrationException("response_too_large");
        using var document = JsonDocument.Parse(content);
        return document.RootElement.Clone();
    }
    public static string String(JsonElement json, string property) => json.ValueKind == JsonValueKind.Object &&
        json.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private async Task<(string Subject, string Email)> ValidateToken(string token, string audience, string nonce, CancellationToken cancellation)
    {
        var parts = token.Split('.');
        if (parts.Length != 3 || token.Length > 32768) throw new GoogleIntegrationException("invalid_identity");
        using var header = JsonDocument.Parse(WebEncoders.Base64UrlDecode(parts[0]));
        using var payload = JsonDocument.Parse(WebEncoders.Base64UrlDecode(parts[1]));
        var h = header.RootElement; var p = payload.RootElement;
        if (h.EnumerateObject().Select(x => x.Name).Distinct().Count() != h.EnumerateObject().Count() ||
            p.EnumerateObject().Select(x => x.Name).Distinct().Count() != p.EnumerateObject().Count() || String(h, "alg") != "RS256") throw new GoogleIntegrationException("invalid_identity");
        var keys = await SigningKeys(String(h, "kid"), cancellation);
        var matching = keys.GetProperty("keys").EnumerateArray().Where(x => String(x, "kid") == String(h, "kid") && String(x, "kty") == "RSA").ToArray();
        if (matching.Length != 1) throw new GoogleIntegrationException("invalid_identity");
        using var rsa = RSA.Create();
        rsa.ImportParameters(new RSAParameters { Modulus = WebEncoders.Base64UrlDecode(String(matching[0], "n")), Exponent = WebEncoders.Base64UrlDecode(String(matching[0], "e")) });
        if (!rsa.VerifyData(Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]), WebEncoders.Base64UrlDecode(parts[2]), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) throw new GoogleIntegrationException("invalid_identity");
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var issuer = String(p, "iss");
        if (issuer is not ("https://accounts.google.com" or "accounts.google.com") || String(p, "aud") != audience ||
            (p.TryGetProperty("azp", out var azp) && azp.GetString() != audience) ||
            !p.TryGetProperty("exp", out var exp) || exp.GetInt64() <= now ||
            !p.TryGetProperty("iat", out var iat) || iat.GetInt64() > now + 60 ||
            !p.TryGetProperty("email_verified", out var verified) || verified.ValueKind != JsonValueKind.True ||
            String(p, "nonce") != nonce || string.IsNullOrWhiteSpace(String(p, "sub"))) throw new GoogleIntegrationException("invalid_identity");
        var email = String(p, "email");
        if (email.Length > 254 || !email.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase)) throw new GoogleIntegrationException("identity_policy_pending");
        return (String(p, "sub"), email.ToLowerInvariant());
    }

    private async Task<JsonElement> SigningKeys(string kid, CancellationToken cancellation)
    {
        await keyLock.WaitAsync(cancellation);
        try
        {
            var now = DateTimeOffset.UtcNow;
            var known = cachedKeys.ValueKind == JsonValueKind.Object && cachedKeys.GetProperty("keys").EnumerateArray().Any(x => String(x, "kid") == kid);
            if (now < keysExpireAt && (known || now < keysFetchedAt.AddSeconds(30))) return cachedKeys;
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v3/certs");
            using var response = await Send(request, cancellation);
            await EnsureSuccess(response, cancellation);
            cachedKeys = await Read(response, cancellation);
            keysFetchedAt = now;
            var maxAge = response.Headers.CacheControl?.MaxAge ?? TimeSpan.FromHours(1);
            keysExpireAt = now.Add(maxAge > TimeSpan.FromHours(6) ? TimeSpan.FromHours(6) : maxAge);
            return cachedKeys;
        }
        finally { keyLock.Release(); }
    }
}
