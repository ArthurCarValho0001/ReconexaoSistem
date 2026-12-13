using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public static class GoogleIntegration
{
    public const string Issuer = "https://accounts.google.com";
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public static string User(HttpContext c) => c.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private static string Session(HttpContext c) => Hash(c.User.FindFirstValue("session")!);
    public static bool Enabled(IConfiguration configuration) => configuration.GetValue<bool>("Google:Enabled");
    public static bool FormsEnabled(IConfiguration configuration) => Enabled(configuration) && configuration.GetValue("Google:FormsEnabled", true);

    public static void AddGoogleIntegration(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton(services => new GoogleVault(
            services.GetRequiredService<IConfiguration>(), services.GetRequiredService<IHostEnvironment>()));
        builder.Services.AddHttpClient("Google", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.MaxResponseContentBufferSize = GoogleTransport.MaxResponseBytes;
        });
        builder.Logging.AddFilter("System.Net.Http.HttpClient.Google", LogLevel.None);
        builder.Services.AddSingleton<IGoogleTransport, GoogleTransport>();
        builder.Services.AddScoped<GoogleFormsImporter>();
        builder.Services.AddHostedService<GoogleFormsWorker>();
    }

    public static GoogleClient Client(IConfiguration configuration, string purpose)
    {
        try
        {
            var path = configuration[purpose == "link" ? "GoogleLink:CredentialsPath" : "GoogleFormsOwner:CredentialsPath"];
            if (string.IsNullOrWhiteSpace(path)) throw new GoogleIntegrationException("not_configured");
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var web = document.RootElement.GetProperty("web");
            var id = web.GetProperty("client_id").GetString()!;
            var secret = web.GetProperty("client_secret").GetString()!;
            var redirect = purpose == "link" ? "https://localhost:5001/api/google/link/callback" : "https://localhost:5001/api/admin/google/forms/callback";
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(secret) ||
                !web.GetProperty("redirect_uris").EnumerateArray().Any(x => x.GetString() == redirect)) throw new GoogleIntegrationException("not_configured");
            return new(id, secret, redirect);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException or InvalidOperationException)
        { throw new GoogleIntegrationException("not_configured"); }
    }

    public static void Audit(FoundationDbContext db, string action, string? actor = null) =>
        db.Set<GoogleAuditEvent>().Add(new() { Event = action, ActorId = actor, CreatedAt = DateTimeOffset.UtcNow });

    public static void MapGoogleIntegration(this WebApplication app)
    {
        var group = app.MapGroup("/api").AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            if (!Enabled(http.RequestServices.GetRequiredService<IConfiguration>())) return Results.Problem(statusCode: 503, title: "Integração Google não configurada.");
            if (HttpMethods.IsPost(http.Request.Method) && http.Request.Path.StartsWithSegments("/api/admin/google/forms") &&
                http.Request.Path != "/api/admin/google/forms/revoke" && !FormsEnabled(http.RequestServices.GetRequiredService<IConfiguration>()))
                return Results.Json(new { status = "google_forms_paused" }, statusCode: 503);
            if (http.Request.ContentLength > 16 * 1024) return Results.BadRequest();
            if (HttpMethods.IsPost(http.Request.Method))
            {
                try { await http.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(http); }
                catch (AntiforgeryValidationException) { return Results.Problem(statusCode: 400, title: "Requisição inválida. Atualize a página."); }
            }
            try { return await next(context); }
            catch (GoogleIntegrationException exception) { return Results.Json(new { status = exception.Code }, statusCode: 503); }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or CryptographicException or FormatException)
            { return Results.Json(new { status = "provider_unavailable" }, statusCode: 503); }
        });
        group.MapPost("/google/link/start", (HttpContext c, FoundationDbContext db, GoogleVault vault, IConfiguration config) => Start("link", c, db, vault, config)).RequireAuthorization(p => p.RequireRole("aluno")).RequireRateLimiting("auth").WithMetadata(BeforeInitialAllowed.Instance);
        group.MapPost("/admin/google/forms/start", (HttpContext c, FoundationDbContext db, GoogleVault vault, IConfiguration config) => Start("owner", c, db, vault, config)).RequireAuthorization(p => p.RequireRole("admin")).RequireRateLimiting("auth");
        group.MapGet("/google/link/callback", (HttpContext c, FoundationDbContext db, GoogleVault vault, IGoogleTransport google, IConfiguration config) => Callback("link", c, db, vault, google, config)).RequireRateLimiting("auth").WithMetadata(BeforeInitialAllowed.Instance);
        group.MapGet("/admin/google/forms/callback", (HttpContext c, FoundationDbContext db, GoogleVault vault, IGoogleTransport google, IConfiguration config) => Callback("owner", c, db, vault, google, config)).RequireRateLimiting("auth").WithMetadata(BeforeInitialAllowed.Instance);
        group.MapGet("/google/attempts/{id:guid}", Attempt).RequireAuthorization().WithMetadata(BeforeInitialAllowed.Instance);
        group.MapPost("/google/attempts/{id:guid}/confirm", Confirm).RequireAuthorization().WithMetadata(BeforeInitialAllowed.Instance);
        group.MapGet("/google/link", async (HttpContext c, FoundationDbContext db) =>
        {
            var link = await db.Set<GoogleIdentityLink>().AsNoTracking().SingleOrDefaultAsync(x => x.UserId == User(c));
            return Results.Ok(new { linked = link is not null, email = link?.Email, linkedAt = link?.LinkedAt });
        }).RequireAuthorization(p => p.RequireRole("aluno")).WithMetadata(BeforeInitialAllowed.Instance);
        var admin = group.MapGroup("/admin/google/forms").RequireAuthorization(p => p.RequireRole("admin"));
        admin.MapGet("/status", async (FoundationDbContext db) =>
        {
            var owner = await db.Set<GoogleOwnerAuthorization>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1);
            return Results.Ok(new { status = owner?.Status ?? "not_authorized", authorizedAt = owner?.AuthorizedAt });
        });
        admin.MapGet("/catalog", async (FoundationDbContext db) => Results.Ok(new { items = await db.Set<GoogleFormRegistration>().AsNoTracking().OrderBy(x => x.RegisteredAt).Select(x => new { x.Id, x.FormId, x.ActivityId, x.Version, x.Kind, x.DayDate, x.ModuleId, x.LessonId, x.Status, x.LastSyncAt, x.LastCompleteScanAt, x.LastError }).ToListAsync() }));
        admin.MapPost("/catalog", Register);
        admin.MapPost("/catalog/{id:guid}/sync", async (Guid id, GoogleFormsImporter importer, HttpContext c) => Results.Ok(await importer.Sync(id, c.RequestAborted)));
        admin.MapGet("/catalog/{id:guid}/responses", Responses);
        admin.MapPost("/revoke", Revoke);
    }

    private static async Task<IResult> Start(string purpose, HttpContext context, FoundationDbContext db, GoogleVault vault, IConfiguration config)
    {
        var client = Client(config, purpose);
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(48));
        var nonce = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var correlation = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var attempt = new GoogleAttempt
        {
            Id = Guid.NewGuid(), StateHash = Hash(state), CorrelationHash = Hash(correlation), UserId = User(context), SessionHash = Session(context), Purpose = purpose,
            Status = "awaiting_google", ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10),
            ProtectedData = vault.Protect(JsonSerializer.Serialize(new GoogleAttemptData(verifier, nonce)), "oauth-attempt")
        };
        db.Add(attempt); Audit(db, "oauth_started", User(context)); await db.SaveChangesAsync();
        context.Response.Cookies.Append(CorrelationCookie(attempt.Id), correlation, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/", MaxAge = TimeSpan.FromMinutes(10), IsEssential = true });
        var query = new Dictionary<string, string?>
        {
            ["client_id"] = client.Id, ["redirect_uri"] = client.RedirectUri, ["response_type"] = "code",
            ["scope"] = purpose == "owner" ? $"openid email {GoogleTransport.BodyScope} {GoogleTransport.ResponsesScope}" : "openid email",
            ["state"] = state, ["nonce"] = nonce, ["code_challenge"] = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
            ["code_challenge_method"] = "S256", ["prompt"] = purpose == "owner" ? "consent select_account" : "select_account"
        };
        if (purpose == "owner") query["access_type"] = "offline";
        return Results.Ok(new { authorizationUrl = QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth", query), attemptId = attempt.Id });
    }

    private static string CorrelationCookie(Guid id) => "__Host-ReconexaoGoogle-" + id.ToString("N");

    private static async Task<IResult> Callback(string purpose, HttpContext c, FoundationDbContext db, GoogleVault vault, IGoogleTransport google, IConfiguration config)
    {
        c.Response.Headers["Referrer-Policy"] = "no-referrer";
        var state = c.Request.Query["state"].ToString();
        if (state.Length is < 20 or > 256 || c.Request.Query["state"].Count != 1) return Results.BadRequest();
        var hash = Hash(state);
        await using var transaction = await db.Database.BeginTransactionAsync(c.RequestAborted);
        var attempt = await db.Set<GoogleAttempt>().FromSqlInterpolated($"SELECT * FROM \"GoogleAttempt\" WHERE \"StateHash\" = {hash} FOR UPDATE").SingleOrDefaultAsync(c.RequestAborted);
        if (attempt is null || attempt.Purpose != purpose || attempt.Status != "awaiting_google" || attempt.ExpiresAt <= DateTimeOffset.UtcNow) return Results.BadRequest();
        var correlation = c.Request.Cookies[CorrelationCookie(attempt.Id)];
        if (string.IsNullOrEmpty(correlation) || correlation.Length > 256 || !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(attempt.CorrelationHash), SHA256.HashData(Encoding.UTF8.GetBytes(correlation)))) return Results.BadRequest();
        c.Response.Cookies.Delete(CorrelationCookie(attempt.Id), new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/" });
        try
        {
            var data = JsonSerializer.Deserialize<GoogleAttemptData>(vault.Unprotect(attempt.ProtectedData, "oauth-attempt"))!;
            if (c.Request.Query.ContainsKey("error")) throw new GoogleIntegrationException("consent_denied");
            var code = c.Request.Query["code"].ToString();
            if (code.Length is < 1 or > 8192 || c.Request.Query["code"].Count != 1) throw new GoogleIntegrationException("invalid_callback");
            var candidate = await google.Exchange(Client(config, purpose), code, data.Verifier, data.Nonce, purpose, c.RequestAborted);
            attempt.ProtectedData = vault.Protect(JsonSerializer.Serialize(new GoogleAttemptData("", "", candidate)), "oauth-attempt");
            attempt.Status = "candidate";
        }
        catch (Exception exception) when (exception is GoogleIntegrationException or HttpRequestException or JsonException or CryptographicException or FormatException or KeyNotFoundException or InvalidOperationException or TaskCanceledException)
        {
            attempt.Status = "failed"; attempt.ProtectedData = "";
        }
        Audit(db, attempt.Status == "candidate" ? "oauth_candidate" : "oauth_failed", attempt.UserId);
        await db.SaveChangesAsync(CancellationToken.None); await transaction.CommitAsync(CancellationToken.None);
        return Results.Redirect("https://localhost:5173/?googleAttempt=" + attempt.Id);
    }

    private static async Task<IResult> Attempt(Guid id, HttpContext c, FoundationDbContext db, GoogleVault vault)
    {
        var attempt = await db.Set<GoogleAttempt>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.UserId == User(c) && x.SessionHash == Session(c));
        if (attempt is null || !CorrectRole(c, attempt.Purpose)) return Results.NotFound();
        var expired = attempt.ExpiresAt <= DateTimeOffset.UtcNow;
        var candidate = attempt.Status == "candidate" && !expired ? JsonSerializer.Deserialize<GoogleAttemptData>(vault.Unprotect(attempt.ProtectedData, "oauth-attempt"))?.Candidate : null;
        return Results.Ok(new { attempt.Id, attempt.Purpose, status = expired ? "expired" : attempt.Status, email = candidate?.Email, attempt.ExpiresAt });
    }

    private static bool CorrectRole(HttpContext c, string purpose) => c.User.IsInRole(purpose == "link" ? "aluno" : "admin");
    private static async Task<IResult> Confirm(Guid id, HttpContext c, FoundationDbContext db, GoogleVault vault)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(c.RequestAborted);
        var attempt = await db.Set<GoogleAttempt>().FromSqlInterpolated($"SELECT * FROM \"GoogleAttempt\" WHERE \"Id\" = {id} FOR UPDATE").SingleOrDefaultAsync(c.RequestAborted);
        if (attempt is null || attempt.UserId != User(c) || attempt.SessionHash != Session(c) || !CorrectRole(c, attempt.Purpose)) return Results.NotFound();
        if (attempt.Status != "candidate" || attempt.ExpiresAt <= DateTimeOffset.UtcNow) return Results.Conflict(new { status = "attempt_unavailable" });
        var userId = User(c);
        var sessionUser = await db.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {userId} FOR UPDATE").SingleOrDefaultAsync(c.RequestAborted);
        if (sessionUser is null || sessionUser.CurrentSessionId != c.User.FindFirstValue("session") ||
            sessionUser.SecurityStamp != c.User.FindFirstValue("stamp") || sessionUser.Role != c.User.FindFirstValue(ClaimTypes.Role)) return Results.Unauthorized();
        var candidate = JsonSerializer.Deserialize<GoogleAttemptData>(vault.Unprotect(attempt.ProtectedData, "oauth-attempt"))!.Candidate!;
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504001)");
        if (attempt.Purpose == "link")
        {
            var existing = await db.Set<GoogleIdentityLink>().SingleOrDefaultAsync(x => x.UserId == User(c) || x.Subject == candidate.Subject || x.Email == candidate.Email);
            if (existing is not null) return Results.Conflict(new { status = "link_exists_or_policy_pending" });
            db.Add(new GoogleIdentityLink { UserId = User(c), Issuer = Issuer, Subject = candidate.Subject, Email = candidate.Email, LinkedAt = DateTimeOffset.UtcNow });
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504003)");
            var owner = await db.Set<GoogleOwnerAuthorization>().SingleOrDefaultAsync(x => x.Id == 1);
            if (owner is not null)
            {
                if (owner.Subject != candidate.Subject) return Results.Conflict(new { status = "owner_change_policy_pending" });
            }
            else { owner = new() { Id = 1, Subject = candidate.Subject, ProtectedTokens = "", Status = "", AuthorizedBy = User(c) }; db.Add(owner); }
            owner.ProtectedTokens = vault.Protect(JsonSerializer.Serialize(candidate.Tokens!), "owner-tokens");
            owner.Status = "authorized"; owner.AuthorizedAt = DateTimeOffset.UtcNow; owner.AuthorizedBy = User(c);
        }
        attempt.Status = "used"; attempt.ProtectedData = "";
        Audit(db, attempt.Purpose == "link" ? "google_linked" : "owner_authorized", User(c));
        await db.SaveChangesAsync(c.RequestAborted); await transaction.CommitAsync(c.RequestAborted);
        return Results.Ok(new { status = "confirmed" });
    }

    public sealed record RegisterInput(string FormId, string ActivityId, int Version, string Kind, DateOnly? DayDate, bool OperatorConfirmed,
        Guid? ModuleId = null, Guid? LessonId = null);
    private static async Task<IResult> Register(RegisterInput input, HttpContext c, FoundationDbContext db, GoogleFormsImporter importer)
    {
        if (!input.OperatorConfirmed || string.IsNullOrWhiteSpace(input.FormId) || input.FormId.Length > 200 || !input.FormId.All(x => char.IsAsciiLetterOrDigit(x) || x is '-' or '_') ||
            string.IsNullOrWhiteSpace(input.ActivityId) || input.ActivityId.Length > 100 || input.Version < 1 || input.Kind is not ("proof" or "common" or "day" or "initial" or "followup") ||
            (input.Kind == "day" ? input.DayDate is null : input.DayDate is not null)) return Results.BadRequest(new { status = "configuration_incomplete" });
        await using var transaction = await db.Database.BeginTransactionAsync(c.RequestAborted);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504002)");
        if ((input.ModuleId.HasValue || input.LessonId.HasValue) &&
            (input.Kind != "common" || input.ModuleId.HasValue && input.LessonId.HasValue ||
             input.ModuleId is Guid module && !await db.Set<CourseModule>().AnyAsync(x => x.Id == module, c.RequestAborted) ||
             input.LessonId is Guid lesson && !await db.Set<CourseLesson>().AnyAsync(x => x.Id == lesson && !x.Archived, c.RequestAborted)))
            return Results.BadRequest(new { status = "invalid_exercise_placement" });
        if (await db.Set<GoogleFormRegistration>().AnyAsync(x => x.FormId == input.FormId || (x.ActivityId == input.ActivityId && x.Version == input.Version))) return Results.Conflict();
        var definition = await db.Set<GoogleActivityDefinition>().SingleOrDefaultAsync(x => x.ActivityId == input.ActivityId);
        if ((definition is not null && definition.Kind != input.Kind) || await db.Set<GoogleFormRegistration>().AnyAsync(x => x.ActivityId == input.ActivityId && x.Kind != input.Kind)) return Results.Conflict(new { status = "activity_kind_conflict" });
        if (input.Kind == "initial" && (await db.Set<GoogleActivityDefinition>().AnyAsync(x => x.Kind == "initial" && x.ActivityId != input.ActivityId) ||
            await db.Set<GoogleFormRegistration>().AnyAsync(x => x.Kind == "initial" && x.ActivityId != input.ActivityId))) return Results.Conflict(new { status = "initial_activity_exists" });
        var snapshot = await importer.ReadSnapshot(input.FormId, c.RequestAborted);
        if (!GoogleFormsImporter.Verified(snapshot) || !GoogleFormsImporter.Supported(snapshot, input.Kind == "proof" || input.Kind == "day")) return Results.BadRequest(new { status = "form_configuration_invalid" });
        var form = new GoogleFormRegistration
        {
            Id = Guid.NewGuid(), FormId = input.FormId, ActivityId = input.ActivityId, Version = input.Version, Kind = input.Kind, DayDate = input.DayDate,
            ModuleId = input.ModuleId, LessonId = input.LessonId,
            Snapshot = snapshot.GetRawText(), SnapshotHash = GoogleFormsImporter.SnapshotHash(snapshot), Status = "active", RegisteredBy = User(c), RegisteredAt = DateTimeOffset.UtcNow, NextSyncAt = DateTimeOffset.UtcNow
        };
        if (definition is null) db.Add(new GoogleActivityDefinition { ActivityId = input.ActivityId, Kind = input.Kind });
        db.Add(form); Audit(db, "form_registered", User(c)); await db.SaveChangesAsync(); await transaction.CommitAsync();
        return Results.Created($"/api/admin/google/forms/catalog/{form.Id}", new { form.Id, form.Status });
    }

    private static async Task<IResult> Responses(Guid id, HttpContext c, FoundationDbContext db, GoogleVault vault)
    {
        var limit = int.TryParse(c.Request.Query["limit"], out var requested) ? Math.Clamp(requested, 1, 50) : 20;
        var after = long.TryParse(c.Request.Query["after"], out var cursor) ? cursor : 0;
        var rows = await db.Set<GoogleImportedResponse>().AsNoTracking().Where(x => x.RegistrationId == id && x.Id > after).OrderBy(x => x.Id).Take(limit + 1).ToListAsync();
        var userIds = rows.Select(x => x.AssociatedUserId).Where(x => x is not null).ToArray();
        var authors = await db.Users.AsNoTracking().Where(x => userIds.Contains(x.Id)).Select(x => new { x.Id, x.Email }).ToDictionaryAsync(x => x.Id);
        var items = rows.Take(limit).Select(x => new { id = x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), x.ResponseId, x.State, x.AssociatedUserId, author = x.AssociatedUserId is not null ? authors.GetValueOrDefault(x.AssociatedUserId) : null, x.CreatedAt, x.SubmittedAt, x.ReceivedAt, response = JsonSerializer.Deserialize<JsonElement>(vault.Unprotect(x.ProtectedResponse, "form-response")) }).ToArray();
        return Results.Ok(new { items, nextCursor = rows.Count > limit ? items.Last().id : null });
    }

    public sealed record RevokeInput(bool ConfirmProjectRevocation);
    private static async Task<IResult> Revoke(RevokeInput input, HttpContext c, FoundationDbContext db, GoogleVault vault, IGoogleTransport google)
    {
        if (!input.ConfirmProjectRevocation) return Results.BadRequest(new { status = "project_revocation_confirmation_required" });
        await using var transaction = await db.Database.BeginTransactionAsync(c.RequestAborted);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504003)");
        var owner = await db.Set<GoogleOwnerAuthorization>().SingleOrDefaultAsync(x => x.Id == 1);
        if (owner is null || owner.Status == "revoked") return Results.NoContent();
        var tokens = JsonSerializer.Deserialize<GoogleTokens>(vault.Unprotect(owner.ProtectedTokens, "owner-tokens"))!;
        await google.Revoke(tokens.RefreshToken ?? tokens.AccessToken, c.RequestAborted);
        owner.ProtectedTokens = ""; owner.Status = "revoked"; Audit(db, "owner_project_grant_revoked", User(c));
        await db.SaveChangesAsync(c.RequestAborted); await transaction.CommitAsync(c.RequestAborted);
        return Results.NoContent();
    }
}
