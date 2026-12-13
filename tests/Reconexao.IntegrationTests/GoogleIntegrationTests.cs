using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class GoogleIntegrationTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "reconexao-google-" + Guid.NewGuid().ToString("N"));
    private readonly string password = "Ficticia-Aa1!" + Guid.NewGuid().ToString("N");
    private readonly string googleEmail = "ficticio-" + Guid.NewGuid().ToString("N") + "@gmail.com";
    private readonly GoogleFake fake = new();
    private Factory factory = null!;
    private AppUser student = null!;
    private AppUser admin = null!;
    private AppUser? secondStudent;

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION") ?? throw new InvalidOperationException("Use comando local test.");
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host != "127.0.0.1" || target.Port != 55433 || target.Database != "reconexao_test" || target.Username != "reconexao_test_app") throw new InvalidOperationException("Somente test isolado.");
        Directory.CreateDirectory(directory);
        foreach (var purpose in new[] { "link", "owner" })
        {
            var redirect = purpose == "link" ? "https://localhost:5001/api/google/link/callback" : "https://localhost:5001/api/admin/google/forms/callback";
            await File.WriteAllTextAsync(Path.Combine(directory, purpose + ".json"), JsonSerializer.Serialize(new { web = new { client_id = "FICTICIO_" + purpose, client_secret = "FICTICIO_TEST_ONLY", redirect_uris = new[] { redirect } } }));
        }
        fake.Email = googleEmail;
        factory = new Factory(connection, directory, fake);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        await db.Database.MigrateAsync();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        student = new() { UserName = "google-" + Guid.NewGuid().ToString("N") + "@example.test", Role = "aluno" }; student.Email = student.UserName;
        admin = new() { UserName = "google-" + Guid.NewGuid().ToString("N") + "@example.test", Role = "admin" }; admin.Email = admin.UserName;
        Assert.True((await manager.CreateAsync(student, password)).Succeeded);
        Assert.True((await manager.CreateAsync(admin, password)).Succeeded);
    }
    public async Task DisposeAsync()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var forms = db.Set<GoogleFormRegistration>().Where(x => x.RegisteredBy == admin.Id).Select(x => x.Id);
            var activityIds = await db.Set<GoogleFormRegistration>().Where(x => x.RegisteredBy == admin.Id).Select(x => x.ActivityId).Distinct().ToListAsync();
            var responses = db.Set<GoogleImportedResponse>().Where(x => forms.Contains(x.RegistrationId)).Select(x => x.Id);
            var completions = db.Set<GoogleActivityCompletion>().Where(x => x.RegistrationId.HasValue && forms.Contains(x.RegistrationId.Value));
            await db.Set<PointAward>().Where(x => completions.Any(fact => fact.Id == x.CompletionId)).ExecuteDeleteAsync();
            await completions.ExecuteDeleteAsync();
            await db.Set<GoogleResponseRevision>().Where(x => responses.Contains(x.ResponseId)).ExecuteDeleteAsync();
            await db.Set<GoogleImportedResponse>().Where(x => forms.Contains(x.RegistrationId)).ExecuteDeleteAsync();
            await db.Set<GoogleFormRegistration>().Where(x => x.RegisteredBy == admin.Id).ExecuteDeleteAsync();
            await db.Set<GoogleActivityDefinition>().Where(x => activityIds.Contains(x.ActivityId)).ExecuteDeleteAsync();
            var secondId = secondStudent?.Id ?? "";
            await db.Set<GoogleIdentityLink>().Where(x => x.UserId == student.Id || x.UserId == secondId).ExecuteDeleteAsync();
            await db.Set<GoogleOwnerAuthorization>().Where(x => x.AuthorizedBy == admin.Id).ExecuteDeleteAsync();
            await db.Set<GoogleAttempt>().Where(x => x.UserId == student.Id || x.UserId == admin.Id || x.UserId == secondId).ExecuteDeleteAsync();
            await db.Set<GoogleAuditEvent>().Where(x => x.ActorId == student.Id || x.ActorId == admin.Id || x.ActorId == secondId).ExecuteDeleteAsync();
            await db.Users.Where(x => x.Id == student.Id || x.Id == admin.Id || x.Id == secondId).ExecuteDeleteAsync();
        }
        await factory.DisposeAsync();
        var absolute = Path.GetFullPath(directory);
        if (!absolute.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Temporário inválido.");
        Directory.Delete(absolute, true);
    }
    private HttpClient Client() => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task<HttpResponseMessage> Post(HttpClient client, string route, object body)
    {
        var csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString());
        return await client.SendAsync(request);
    }
    private async Task Login(HttpClient client, AppUser user) => Assert.Equal(HttpStatusCode.OK, (await Post(client, "/api/auth/login", new { email = user.Email, password })).StatusCode);
    private async Task<Guid> Candidate(HttpClient client, bool owner = false)
    {
        var route = owner ? "/api/admin/google/forms" : "/api/google/link";
        var response = await Post(client, route + "/start", new { });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var start = await response.Content.ReadFromJsonAsync<JsonElement>();
        var uri = new Uri(start.GetProperty("authorizationUrl").GetString()!);
        var query = QueryHelpers.ParseQuery(uri.Query);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.False(query.ContainsKey("include_granted_scopes"));
        if (!owner) Assert.DoesNotContain("forms.", query["scope"].ToString());
        var callback = await client.GetAsync(route + "/callback?code=FICTICIO&state=" + query["state"]);
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(route + "/callback?code=FICTICIO&state=" + query["state"])).StatusCode);
        return start.GetProperty("attemptId").GetGuid();
    }
    private async Task Authorize(HttpClient owner)
    {
        await Login(owner, admin);
        var attempt = await Candidate(owner, true);
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, $"/api/google/attempts/{attempt}/confirm", new { })).StatusCode);
    }
    private async Task Link(HttpClient client)
    {
        await Login(client, student);
        var id = await Candidate(client);
        Assert.Equal(HttpStatusCode.OK, (await Post(client, $"/api/google/attempts/{id}/confirm", new { })).StatusCode);
    }
    private async Task<Guid> Register(HttpClient client, bool confirmed = true, string? activity = null, int version = 1, string kind = "proof", DateOnly? dayDate = null)
    {
        var result = await Post(client, "/api/admin/google/forms/catalog", new { formId = fake.FormId, activityId = activity ?? "proof-" + Guid.NewGuid().ToString("N"), version, kind, dayDate, operatorConfirmed = confirmed });
        Assert.Equal(confirmed ? HttpStatusCode.Created : HttpStatusCode.BadRequest, result.StatusCode);
        return confirmed ? (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid() : Guid.Empty;
    }

    [Fact]
    public async Task LinkRequiresOriginalSessionCsrfAndConsumesCandidateOnce()
    {
        using var client = Client(); using var other = Client();
        await Login(client, student);
        var id = await Candidate(client);
        var current = await client.GetFromJsonAsync<JsonElement>($"/api/google/attempts/{id}");
        Assert.Equal(googleEmail, current.GetProperty("email").GetString());
        Assert.False((await client.GetFromJsonAsync<JsonElement>("/api/google/link")).GetProperty("linked").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/google/attempts/{id}/confirm", new { })).StatusCode);
        await Login(other, student);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, $"/api/google/attempts/{id}/confirm", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(client, $"/api/google/attempts/{id}/confirm", new { })).StatusCode);
        var next = await Candidate(other);
        var confirmations = await Task.WhenAll(Post(other, $"/api/google/attempts/{next}/confirm", new { }), Post(other, $"/api/google/attempts/{next}/confirm", new { }));
        Assert.Single(confirmations, x => x.StatusCode == HttpStatusCode.OK);
        Assert.Single(confirmations, x => x.StatusCode == HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task StudentCannotStartOwnerOrReadAdminAndReturnAloneDoesNothing()
    {
        using var client = Client();
        await Login(client, student);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(client, "/api/admin/google/forms/start", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/google/forms/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/google/link/callback?state=forjado")).StatusCode);
        Assert.False((await client.GetFromJsonAsync<JsonElement>("/api/google/link")).GetProperty("linked").GetBoolean());
    }

    [Fact]
    public async Task CopiedAuthorizationUrlWithoutBrowserCorrelationCannotCreateCandidate()
    {
        using var client = Client(); using var anotherBrowser = Client(); await Login(client, student);
        var response = await Post(client, "/api/google/link/start", new { });
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), x => x.StartsWith("__Host-ReconexaoGoogle-") && x.Contains("httponly", StringComparison.OrdinalIgnoreCase) && x.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase) && x.Contains("secure", StringComparison.OrdinalIgnoreCase));
        var start = await response.Content.ReadFromJsonAsync<JsonElement>();
        var state = QueryHelpers.ParseQuery(new Uri(start.GetProperty("authorizationUrl").GetString()!).Query)["state"];
        var callback = "/api/google/link/callback?code=FICTICIO&state=" + state;
        Assert.Equal(HttpStatusCode.BadRequest, (await anotherBrowser.GetAsync(callback)).StatusCode);
        var attempt = await client.GetFromJsonAsync<JsonElement>("/api/google/attempts/" + start.GetProperty("attemptId").GetGuid());
        Assert.Equal("awaiting_google", attempt.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync(callback)).StatusCode);
    }

    [Fact]
    public async Task FullPaginationAssociatesOnlyVerifiedLinkedCurrentResponsesAndDeduplicates()
    {
        using var owner = Client(); using var client = Client();
        await Authorize(owner); await Link(client);
        await Register(owner, false);
        var id = await Register(owner);
        var catalog = await owner.GetFromJsonAsync<JsonElement>("/api/admin/google/forms/catalog");
        var registered = Assert.Single(catalog.GetProperty("items").EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal("active", registered.GetProperty("status").GetString());

        fake.Responses = [fake.Response("a", googleEmail), fake.Response("b", "nao-vinculada-ficticia@gmail.com"), fake.Response("old", googleEmail, DateTimeOffset.UtcNow.AddDays(-1))];
        var first = await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { });
        var result = await first.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("synced", result.GetProperty("status").GetString()); Assert.Equal(3, result.GetProperty("imported").GetInt32());
        Assert.Equal(2, result.GetProperty("pending").GetInt32());
        var second = await (await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, second.GetProperty("imported").GetInt32()); Assert.Equal(3, second.GetProperty("unchanged").GetInt32());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var rows = await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).ToListAsync();
        Assert.Single(rows, x => x.AssociatedUserId == student.Id && x.State == "associated");
        Assert.All(rows, x => Assert.DoesNotContain(googleEmail, x.ProtectedResponse));
        Assert.Equal(3, await db.Set<GoogleResponseRevision>().CountAsync(x => rows.Select(r => r.Id).Contains(x.ResponseId)));
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/admin/google/forms/catalog/{id}/responses")).StatusCode);
    }

    [Fact]
    public async Task FutureSubmissionCannotSkipLegitimateResultsAndAnOldFutureCursorRecovers()
    {
        using var owner = Client();
        await Authorize(owner);
        var id = await Register(owner);
        var now = DateTimeOffset.UtcNow;
        fake.Responses = [fake.Response("valid", googleEmail, now), fake.Response("future", googleEmail, now.AddDays(10))];
        await Sync(owner, id);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var form = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id);
        Assert.InRange(form.Watermark!.Value, now.AddMilliseconds(-1), now.AddMilliseconds(1));
        form.Watermark = now.AddDays(10);
        await db.SaveChangesAsync();
        fake.ResponseRequests.Clear();
        Assert.Equal("synced", (await Sync(owner, id)).GetProperty("status").GetString());
        Assert.DoesNotContain("filter=", fake.ResponseRequests[0]);
        await db.Entry(form).ReloadAsync();
        Assert.InRange(form.Watermark!.Value, now.AddMilliseconds(-1), now.AddMilliseconds(1));
    }

    [Fact]
    public async Task ConcurrentFailedAndSuccessfulImportsLeaveOneAwardAndTheSuccessfulStatus()
    {
        using var owner = Client();
        using var learner = Client();
        await Authorize(owner);
        await Link(learner);
        var id = await Register(owner, kind: "initial");
        fake.Responses = [fake.Response("a", googleEmail), fake.Response("b", googleEmail)];
        fake.FailNextSecondPage = true;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        async Task<GoogleSyncResult> Run()
        {
            using var scope = factory.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<GoogleFormsImporter>().Sync(id, timeout.Token);
        }
        var attempts = await Task.WhenAll(Run(), Run());
        Assert.Contains(attempts, r => r.Status == "provider_unavailable");
        Assert.Contains(attempts, r => r.Status == "synced" && r.Imported == 2);
        using var check = factory.Services.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var form = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id);
        Assert.Null(form.LastError);
        var fact = await db.Set<GoogleActivityCompletion>().SingleAsync(x => x.RegistrationId == id);
        var award = await db.Set<PointAward>().SingleAsync(x => x.CompletionId == fact.Id);
        Assert.Equal(student.Id, award.UserId);
        Assert.Equal(10, award.Points);
    }

    [Fact]
    public async Task PageFailureRollsBackWatermarkAndRecoversWithoutLoss()
    {
        using var owner = Client(); await Authorize(owner); var id = await Register(owner);
        fake.Responses = [fake.Response("a", googleEmail), fake.Response("b", googleEmail)]; fake.FailPageTwo = true;
        var failed = await (await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("provider_unavailable", failed.GetProperty("status").GetString());
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            Assert.Empty(await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).ToListAsync());
            Assert.Null((await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id)).Watermark);
        }
        fake.FailPageTwo = false;
        var recovered = await (await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, recovered.GetProperty("imported").GetInt32());
    }

    [Fact]
    public async Task IncompatibleSchemaQuarantinesAndRevokedOwnerCanReauthorizeSameSubject()
    {
        using var owner = Client(); await Authorize(owner); var id = await Register(owner);
        fake.Verified = false;
        var sync = await (await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("quarantined", sync.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(owner, "/api/admin/google/forms/revoke", new { confirmProjectRevocation = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(owner, "/api/admin/google/forms/revoke", new { confirmProjectRevocation = true })).StatusCode);
        Assert.True(fake.Revoked);
        await Authorize(owner);
        Assert.Equal("authorized", (await owner.GetFromJsonAsync<JsonElement>("/api/admin/google/forms/status")).GetProperty("status").GetString());
    }

    [Theory]
    [InlineData("977")]
    [InlineData("977123")]
    [InlineData("999999")]
    public async Task FirstSubmissionWithCoarseCreateAndFineSubmittedPrecisionAssociatesAndPreservesRaw(string extraFractions)
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var created = PrecisionTime(); var submitted = created[..^1] + extraFractions + "Z";
        fake.Responses = [fake.ResponseAt("precision", googleEmail, created, submitted)];
        var result = await Sync(owner, id); Assert.Equal("synced", result.GetProperty("status").GetString()); Assert.Equal(0, result.GetProperty("pending").GetInt32());
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == id);
        Assert.Equal("associated", row.State); Assert.Equal(student.Id, row.AssociatedUserId);
        var raw = JsonSerializer.Deserialize<JsonElement>(scope.ServiceProvider.GetRequiredService<GoogleVault>().Unprotect(row.ProtectedResponse, "form-response"));
        Assert.Equal(created, raw.GetProperty("createTime").GetString()); Assert.Equal(submitted, raw.GetProperty("lastSubmittedTime").GetString());
        await Sync(owner, id);
        Assert.Equal(1, await db.Set<GoogleImportedResponse>().CountAsync(x => x.RegistrationId == id)); Assert.Equal(1, await db.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == row.Id));
    }

    [Theory]
    [InlineData("later_millisecond")]
    [InlineData("later_second")]
    [InlineData("same_precision_microseconds")]
    [InlineData("fine_created")]
    public async Task LaterOrDifferentFinePrecisionTimestampsRemainPending(string variant)
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var created = PrecisionTime(); var coarse = DateTimeOffset.Parse(created, System.Globalization.CultureInfo.InvariantCulture);
        var submitted = variant switch
        {
            "later_second" => coarse.AddSeconds(1).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            "later_millisecond" => coarse.AddMilliseconds(1).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),
            _ => created[..^1] + "200Z"
        };
        if (variant is "same_precision_microseconds" or "fine_created") created = created[..^1] + "100Z";
        if (variant == "fine_created") submitted = submitted[..^1] + "123Z";
        fake.Responses = [fake.ResponseAt("edited", googleEmail, created, submitted)]; await Sync(owner, id);
        using var scope = factory.Services.CreateScope(); var row = await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == id);
        Assert.Equal("edited_policy_pending", row.State); Assert.Null(row.AssociatedUserId);
    }

    [Fact]
    public async Task ContentChangeWithinSameMillisecondRemainsPendingWithTwoRevisions()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var created = PrecisionTime(); var submitted = created[..^1] + "977Z";
        fake.Responses = [fake.ResponseAt("same-id", googleEmail, created, submitted)]; await Sync(owner, id);
        fake.Responses = [fake.ResponseAt("same-id", googleEmail, created, submitted, "OUTRO_FICTICIO")]; await Sync(owner, id); await Sync(owner, id);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == id);
        Assert.Equal("edited_policy_pending", row.State); Assert.Null(row.AssociatedUserId); Assert.Equal(2, await db.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == row.Id));
    }

    [Fact]
    public async Task LegacySingleRevisionPrecisionFalsePositiveIsReassessedWithoutDuplicate()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var created = PrecisionTime(); var submitted = created[..^1] + "977Z";
        var payload = fake.ResponseAt("legacy", googleEmail, created, submitted); fake.Responses = [payload];
        var responseId = await SeedLegacy(id, payload, "edited_policy_pending");
        var first = await Sync(owner, id); Assert.Equal(0, first.GetProperty("imported").GetInt32()); Assert.Equal(0, first.GetProperty("revised").GetInt32());
        await Sync(owner, id);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.Id == responseId);
        Assert.Equal("associated", row.State); Assert.Equal(student.Id, row.AssociatedUserId);
        Assert.Equal(1, await db.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == responseId));
        Assert.Equal(1, await db.Set<GoogleImportedResponse>().CountAsync(x => x.RegistrationId == id));
        Assert.Equal(1, await db.Set<GoogleAuditEvent>().CountAsync(x => x.Event == "response_timestamp_precision_reassessed" && x.CreatedAt >= row.ReceivedAt));
        Assert.Empty(await db.Set<GoogleActivityCompletion>().ToListAsync());
    }

    [Fact]
    public async Task LegacyInitialReassessmentRecordsSingleCompletionAnchoredToOriginalRevision()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client);
        var id = await Register(owner, activity: "initial-" + Guid.NewGuid().ToString("N"), kind: "initial");
        var created = PrecisionTime(); var payload = fake.ResponseAt("legacy-initial", googleEmail, created, created[..^1] + "977Z"); fake.Responses = [payload];
        var responseId = await SeedLegacy(id, payload, "edited_policy_pending");
        await Sync(owner, id); await Sync(owner, id);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.Id == responseId); Assert.Equal("associated", row.State);
        var revision = await db.Set<GoogleResponseRevision>().SingleAsync(x => x.ResponseId == responseId);
        var completion = Assert.Single(await db.Set<GoogleActivityCompletion>().ToListAsync());
        Assert.Equal(student.Id, completion.UserId); Assert.Equal("initial", completion.Kind); Assert.Equal(id, completion.RegistrationId);
        Assert.Equal(revision.Id, completion.RevisionId); Assert.Equal(row.SubmittedAt, completion.SubmittedAt);
        Assert.Equal(1, await db.Set<GoogleAuditEvent>().CountAsync(x => x.Event == "activity_first_completion_recorded"));
        var entry = await client.GetFromJsonAsync<JsonElement>("/api/student/entry"); Assert.True(entry.GetProperty("initialCompleted").GetBoolean());
    }

    [Fact]
    public async Task LegacyInitialReassessmentBeforeLinkCreatesNoCompletion()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client);
        var id = await Register(owner, activity: "initial-" + Guid.NewGuid().ToString("N"), kind: "initial");
        var created = PrecisionTime(); var payload = fake.ResponseAt("legacy-initial-before-link", googleEmail, created, created[..^1] + "977Z"); fake.Responses = [payload];
        var responseId = await SeedLegacy(id, payload, "edited_policy_pending");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var link = await db.Set<GoogleIdentityLink>().SingleAsync(x => x.UserId == student.Id);
            link.LinkedAt = DateTimeOffset.Parse(created, System.Globalization.CultureInfo.InvariantCulture).AddSeconds(1); await db.SaveChangesAsync();
        }
        await Sync(owner, id);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.Id == responseId);
            Assert.Equal("edited_policy_pending", row.State); Assert.Null(row.AssociatedUserId); Assert.Empty(await db.Set<GoogleActivityCompletion>().ToListAsync());
        }
    }

    [Fact]
    public async Task LegacyInitialReassessmentKeepsExistingCompletionForActivity()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client);
        var id = await Register(owner, activity: "initial-" + Guid.NewGuid().ToString("N"), kind: "initial");
        var firstAt = PrecisionTime(); var first = fake.ResponseAt("valid-first", googleEmail, firstAt, firstAt); fake.Responses = [first]; await Sync(owner, id);
        long originalId; long originalRevision;
        using (var scope = factory.Services.CreateScope())
        {
            var original = Assert.Single(await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<GoogleActivityCompletion>().ToListAsync());
            originalId = original.Id; originalRevision = original.RevisionId ?? throw new InvalidOperationException("A conclusão Google exige revisão.");
        }
        var created = PrecisionTime(); var legacy = fake.ResponseAt("legacy-extra", googleEmail, created, created[..^1] + "977Z");
        var responseId = await SeedLegacy(id, legacy, "edited_policy_pending"); fake.Responses = [first, legacy]; await Sync(owner, id); await Sync(owner, id);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            Assert.Equal("associated", (await db.Set<GoogleImportedResponse>().SingleAsync(x => x.Id == responseId)).State);
            var kept = Assert.Single(await db.Set<GoogleActivityCompletion>().ToListAsync()); Assert.Equal(originalId, kept.Id); Assert.Equal(originalRevision, kept.RevisionId);
        }
    }

    [Theory]
    [InlineData("unlinked")]
    [InlineData("before_link")]
    [InlineData("before_registration")]
    public async Task PrecisionCorrectionDoesNotReassociateOtherPendingReasons(string state)
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var created = PrecisionTime(); var payload = fake.ResponseAt("legacy-other-state", googleEmail, created, created[..^1] + "977Z"); fake.Responses = [payload];
        var responseId = await SeedLegacy(id, payload, state); await Sync(owner, id);
        using var scope = factory.Services.CreateScope(); var row = await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<GoogleImportedResponse>().SingleAsync(x => x.Id == responseId);
        Assert.Equal(state, row.State); Assert.Null(row.AssociatedUserId);
    }

    [Fact]
    public async Task SingleRevisionCorrectionStillRequiresOriginalLinkAndCompatibleSchema()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var created = PrecisionTime(); var payload = fake.ResponseAt("legacy-guards", googleEmail, created, created[..^1] + "977Z"); fake.Responses = [payload];
        var responseId = await SeedLegacy(id, payload, "edited_policy_pending");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var link = await db.Set<GoogleIdentityLink>().SingleAsync(x => x.UserId == student.Id);
            link.LinkedAt = DateTimeOffset.Parse(created, System.Globalization.CultureInfo.InvariantCulture).AddTicks(5000); await db.SaveChangesAsync();
        }
        await Sync(owner, id);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.Id == responseId);
            Assert.Equal("edited_policy_pending", row.State); Assert.Null(row.AssociatedUserId);
            var link = await db.Set<GoogleIdentityLink>().SingleAsync(x => x.UserId == student.Id); link.LinkedAt = row.CreatedAt.AddSeconds(-1); await db.SaveChangesAsync();
        }
        fake.SchemaVariant = 1;
        var result = await Sync(owner, id); Assert.Equal("quarantined", result.GetProperty("status").GetString());
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.Id == responseId);
            Assert.Equal("edited_policy_pending", row.State); Assert.Null(row.AssociatedUserId); Assert.Equal(1, await db.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == responseId));
        }
    }

    [Fact]
    public async Task RemainingRecoveryPreservesBaselineAcrossHostRestartAndRepeatedRetries()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var original = fake.Response("baseline", googleEmail); fake.Responses = [original]; await Sync(owner, id);
        GoogleImportedResponse baseline; DateTimeOffset? watermark; DateTimeOffset? lastSync; GoogleVault vault;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            baseline = await db.Set<GoogleImportedResponse>().AsNoTracking().SingleAsync(x => x.RegistrationId == id);
            var form = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleAsync(x => x.Id == id);
            watermark = form.Watermark; lastSync = form.LastSyncAt; vault = scope.ServiceProvider.GetRequiredService<GoogleVault>();
        }
        fake.Responses = [fake.Response("new-first-page", googleEmail), original, fake.Response("new-third-page", googleEmail)];
        fake.ResponseRequests.Clear(); fake.FailPageTwo = true;
        Assert.Equal("provider_unavailable", (await Sync(owner, id)).GetProperty("status").GetString());
        Assert.Equal(2, fake.ResponseRequests.Count);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == id);
            Assert.Equal(baseline.Id, row.Id); Assert.Equal(baseline.ProtectedResponse, row.ProtectedResponse);
            Assert.Equal(1, await db.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == row.Id));
            var form = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id);
            Assert.Equal(watermark, form.Watermark); Assert.Equal(lastSync, form.LastSyncAt); Assert.Equal("provider_unavailable", form.LastError);
        }
        var connection = Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION")!;
        await factory.DisposeAsync(); factory = new Factory(connection, directory, fake, vault);
        using var restarted = Client(); await Login(restarted, admin); fake.FailPageTwo = false; fake.ResponseRequests.Clear();
        var recovered = await Sync(restarted, id); Assert.Equal(2, recovered.GetProperty("imported").GetInt32());
        Assert.Equal(3, fake.ResponseRequests.Count);
        foreach (var _ in Enumerable.Range(0, 2))
        {
            var repeated = await Sync(restarted, id); Assert.Equal(0, repeated.GetProperty("imported").GetInt32()); Assert.Equal(3, repeated.GetProperty("unchanged").GetInt32());
        }
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var rows = await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).ToListAsync();
            Assert.Equal(3, rows.Count); Assert.All(rows, r => Assert.Equal(student.Id, r.AssociatedUserId));
            Assert.Equal(baseline.ProtectedResponse, rows.Single(r => r.Id == baseline.Id).ProtectedResponse);
            Assert.Equal(3, await db.Set<GoogleResponseRevision>().CountAsync(x => rows.Select(r => r.Id).Contains(x.ResponseId)));
            var form = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id); Assert.Null(form.LastError); Assert.True(form.Watermark >= watermark);
        }
    }

    [Fact]
    public async Task RemainingPaginationRecordsThreePagesStableFiltersAndDuplicateOverlap()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        fake.Responses = [fake.Response("baseline", googleEmail)]; await Sync(owner, id);
        var time = DateTimeOffset.UtcNow;
        var first = fake.Response("z-unordered", googleEmail, time); var second = fake.Response("a-unordered", googleEmail, time);
        fake.Responses = [first, second, first]; fake.ResponseRequests.Clear();
        var result = await Sync(owner, id);
        Assert.Equal(2, result.GetProperty("imported").GetInt32()); Assert.Equal(1, result.GetProperty("unchanged").GetInt32());
        var queries = fake.ResponseRequests.Select(p => QueryHelpers.ParseQuery(new Uri("https://forms.googleapis.com" + p).Query)).ToArray();
        Assert.Equal(3, queries.Length); Assert.False(queries[0].ContainsKey("pageToken")); Assert.Equal("1", queries[1]["pageToken"].ToString()); Assert.Equal("2", queries[2]["pageToken"].ToString());
        Assert.All(queries, q => { Assert.Equal("100", q["pageSize"].ToString()); Assert.NotEmpty(q["filter"].ToString()); Assert.Equal(queries[0]["filter"].ToString(), q["filter"].ToString()); });
        var seen = new HashSet<string>(); string? cursor = null; var pages = 0;
        do
        {
            var page = await owner.GetFromJsonAsync<JsonElement>($"/api/admin/google/forms/catalog/{id}/responses?limit=1" + (cursor is null ? "" : "&after=" + cursor));
            Assert.Single(page.GetProperty("items").EnumerateArray()); Assert.True(seen.Add(page.GetProperty("items")[0].GetProperty("id").GetString()!));
            cursor = page.GetProperty("nextCursor").GetString(); pages++;
        } while (cursor is not null);
        Assert.Equal(3, pages); Assert.Equal(3, seen.Count);
    }

    [Fact]
    public async Task RemainingDivergentLinkedAccountIgnoresTypedIdentityOfA()
    {
        using var owner = Client(); using var a = Client(); using var b = Client(); await Authorize(owner); await Link(a);
        using (var scope = factory.Services.CreateScope())
        {
            secondStudent = new() { UserName = "ficticio-b-" + Guid.NewGuid().ToString("N") + "@example.test", Role = "aluno" }; secondStudent.Email = secondStudent.UserName;
            Assert.True((await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().CreateAsync(secondStudent, password)).Succeeded);
        }
        fake.Email = "ficticio-b-" + Guid.NewGuid().ToString("N") + "@gmail.com";
        await Login(b, secondStudent); var candidate = await Candidate(b); Assert.Equal(HttpStatusCode.OK, (await Post(b, $"/api/google/attempts/{candidate}/confirm", new { })).StatusCode);
        var id = await Register(owner); var time = PrecisionTime();
        fake.Responses = [fake.ResponseAt("from-b", fake.Email, time, time, googleEmail + " " + student.Id), fake.ResponseAt("unlinked", "nao-vinculada-ficticia@gmail.com", time, time, googleEmail + " " + student.Id)];
        await Sync(owner, id);
        using var check = factory.Services.CreateScope(); var dbCheck = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var rows = await dbCheck.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).ToListAsync();
        var linked = rows.Single(x => x.ResponseId == "from-b"); Assert.Equal("associated", linked.State); Assert.Equal(secondStudent.Id, linked.AssociatedUserId);
        var unlinked = rows.Single(x => x.ResponseId == "unlinked"); Assert.Equal("unlinked", unlinked.State); Assert.Null(unlinked.AssociatedUserId);
        Assert.DoesNotContain(rows, x => x.AssociatedUserId == student.Id);
    }

    [Fact]
    public async Task RemainingSchemaChangeDuringScanRollsBackNewRowsAndQuarantines()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var old = fake.Response("baseline", googleEmail); fake.Responses = [old]; await Sync(owner, id);
        GoogleImportedResponse baseline; GoogleFormRegistration prior;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); baseline = await db.Set<GoogleImportedResponse>().AsNoTracking().SingleAsync(x => x.RegistrationId == id);
            prior = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleAsync(x => x.Id == id);
        }
        fake.Responses = [fake.Response("new", googleEmail), old]; fake.SnapshotReads = 0; fake.ChangeSchemaOnSnapshotRead = 2;
        Assert.Equal("configuration_changed_during_scan", (await Sync(owner, id)).GetProperty("status").GetString());
        using var check = factory.Services.CreateScope(); var dbCheck = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var row = await dbCheck.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == id);
        Assert.Equal(baseline.Id, row.Id); Assert.Equal(baseline.ProtectedResponse, row.ProtectedResponse); Assert.Equal(student.Id, row.AssociatedUserId);
        Assert.Equal(1, await dbCheck.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == row.Id));
        var form = await dbCheck.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id);
        Assert.Equal("quarantined", form.Status); Assert.Equal(prior.SnapshotHash, form.SnapshotHash); Assert.Equal(prior.Watermark, form.Watermark); Assert.Equal(prior.LastSyncAt, form.LastSyncAt);
    }

    [Fact]
    public async Task RemainingNewVersionUsesDifferentFormAndPreservesOriginalResponse()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client);
        var activity = "ficticia-" + Guid.NewGuid().ToString("N"); var formIdV1 = fake.FormId; var v1 = await Register(owner, activity: activity);
        fake.Responses = [fake.Response("same-provider-id", googleEmail)]; await Sync(owner, v1);
        GoogleImportedResponse original; string snapshot;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); original = await db.Set<GoogleImportedResponse>().AsNoTracking().SingleAsync(x => x.RegistrationId == v1);
            snapshot = (await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == v1)).Snapshot;
        }
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, "/api/admin/google/forms/catalog", new { formId = formIdV1, activityId = activity, version = 2, kind = "proof", operatorConfirmed = true })).StatusCode);
        fake.FormId = "FICTICIO_V2_" + Guid.NewGuid().ToString("N"); var v2 = await Register(owner, activity: activity, version: 2);
        fake.Responses = [fake.Response("same-provider-id", googleEmail)]; await Sync(owner, v2); await Sync(owner, v2);
        using var check = factory.Services.CreateScope(); var dbCheck = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var first = await dbCheck.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == v1); var second = await dbCheck.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == v2);
        Assert.Equal(original.Id, first.Id); Assert.Equal(original.ProtectedResponse, first.ProtectedResponse); Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(student.Id, second.AssociatedUserId); Assert.Equal(first.ResponseId, second.ResponseId);
        Assert.Equal(snapshot, (await dbCheck.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == v1)).Snapshot);
        Assert.Equal(2, (await dbCheck.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == v2)).Version);
        Assert.Equal(2, await dbCheck.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == first.Id || x.ResponseId == second.Id));
    }

    [Fact]
    public async Task RemainingOlderChangedObservationPreservesLatestAndDeduplicatesRevision()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        var created = DateTimeOffset.Parse(PrecisionTime(), System.Globalization.CultureInfo.InvariantCulture); var latest = created.AddMilliseconds(5).ToString("O");
        fake.Responses = [fake.ResponseAt("stale", googleEmail, latest, latest, "LATEST_FICTICIO")]; await Sync(owner, id);
        GoogleImportedResponse original;
        using (var scope = factory.Services.CreateScope()) original = await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<GoogleImportedResponse>().AsNoTracking().SingleAsync(x => x.RegistrationId == id);
        fake.Responses = [fake.ResponseAt("stale", googleEmail, created.ToString("O"), created.ToString("O"), "OLDER_FICTICIO")];
        var changed = await Sync(owner, id); Assert.Equal(1, changed.GetProperty("revised").GetInt32()); Assert.Equal(1, changed.GetProperty("pending").GetInt32());
        var repeat = await Sync(owner, id); Assert.Equal(0, repeat.GetProperty("revised").GetInt32()); Assert.Equal(1, repeat.GetProperty("unchanged").GetInt32());
        using var check = factory.Services.CreateScope(); var db = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var row = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == id);
        Assert.Equal("edited_policy_pending", row.State); Assert.Null(row.AssociatedUserId); Assert.Equal(original.ProtectedResponse, row.ProtectedResponse);
        Assert.Equal(original.ContentHash, row.ContentHash); Assert.Equal(original.SubmittedAt, row.SubmittedAt);
        Assert.Equal(2, await db.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == row.Id));
        Assert.Equal(1, await db.Set<GoogleAuditEvent>().CountAsync(x => x.Event == "response_stale_revision_observed" && x.CreatedAt >= original.ReceivedAt));
        Assert.Equal(original.SubmittedAt, (await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id)).Watermark);
    }

    [Theory]
    [InlineData("2026-10-30T02:59:59.999999Z", "outside_day")]
    [InlineData("2026-10-30T03:00:00Z", "associated")]
    [InlineData("2026-10-31T02:59:59.999999Z", "associated")]
    [InlineData("2026-10-31T03:00:00Z", "outside_day")]
    public async Task RemainingDayUsesBrasiliaSubmissionWindowEvenWhenImportedLater(string submitted, string state)
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner, kind: "day", dayDate: new DateOnly(2026, 10, 30));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var form = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id);
            form.RegisteredAt = DateTimeOffset.Parse("2026-10-28T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
            (await db.Set<GoogleIdentityLink>().SingleAsync(x => x.UserId == student.Id)).LinkedAt = form.RegisteredAt; await db.SaveChangesAsync();
            await EntryTestFixtures.InitialCompletion(db, scope.ServiceProvider.GetRequiredService<GoogleVault>(), student.Id, admin.Id,
                "day-fixture-initial-" + Guid.NewGuid().ToString("N"), form.RegisteredAt);
        }
        fake.Responses = [fake.ResponseAt("day-boundary", googleEmail, submitted, submitted)]; await Sync(owner, id);
        using var check = factory.Services.CreateScope(); var row = await check.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == id);
        Assert.Equal(state, row.State); Assert.Equal(state == "associated" ? student.Id : null, row.AssociatedUserId);
        Assert.True(row.ReceivedAt > DateTimeOffset.Parse("2026-10-31T03:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task RemainingRepeatedPageTokenFailsWithoutCommittingPartialRows()
    {
        using var owner = Client(); await Authorize(owner); var id = await Register(owner);
        fake.Responses = [fake.Response("one", googleEmail), fake.Response("two", googleEmail)]; fake.RepeatPageToken = true;
        Assert.Equal("pagination_invalid", (await Sync(owner, id)).GetProperty("status").GetString());
        Assert.Equal(2, fake.ResponseRequests.Count);
        using var check = factory.Services.CreateScope(); var db = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        Assert.Empty(await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).ToListAsync());
        Assert.Null((await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id)).Watermark);
    }

    [Theory]
    [InlineData(1, "synced")]
    [InlineData(2, "reauthorization_required")]
    public async Task RemainingUnauthorizedGetRefreshesOnceWithoutUnboundedRetry(int unauthorizedGets, string status)
    {
        using var owner = Client(); await Authorize(owner); var id = await Register(owner);
        fake.UnauthorizedGetsRemaining = unauthorizedGets;
        Assert.Equal(status, (await Sync(owner, id)).GetProperty("status").GetString()); Assert.Equal(1, fake.RefreshCalls);
        using var check = factory.Services.CreateScope(); var db = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        Assert.Equal(status == "synced" ? "authorized" : "reauthorization_required", (await db.Set<GoogleOwnerAuthorization>().SingleAsync()).Status);
    }

    [Fact]
    public async Task RemainingConcurrentImportersSerializeWithoutDuplicatingRowsOrRevisions()
    {
        using var owner = Client(); using var client = Client(); await Authorize(owner); await Link(client); var id = await Register(owner);
        fake.Responses = [fake.Response("one", googleEmail), fake.Response("two", googleEmail), fake.Response("three", googleEmail)];
        async Task<GoogleSyncResult> Run()
        {
            using var scope = factory.Services.CreateScope(); return await scope.ServiceProvider.GetRequiredService<GoogleFormsImporter>().Sync(id, CancellationToken.None);
        }
        var results = await Task.WhenAll(Run(), Run()); Assert.All(results, r => Assert.Equal("synced", r.Status));
        Assert.Equal(new[] { 0, 3 }, results.Select(r => r.Imported).Order().ToArray()); Assert.Equal(new[] { 0, 3 }, results.Select(r => r.Unchanged).Order().ToArray());
        using var check = factory.Services.CreateScope(); var db = check.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var ids = await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).Select(x => x.Id).ToArrayAsync();
        Assert.Equal(3, ids.Length); Assert.Equal(3, await db.Set<GoogleResponseRevision>().CountAsync(x => ids.Contains(x.ResponseId)));
    }

    [Fact]
    public async Task RemainingCancellationAfterFirstPageRollsBackAndRetryRecovers()
    {
        using var owner = Client(); await Authorize(owner); var id = await Register(owner);
        fake.Responses = [fake.Response("one", googleEmail), fake.Response("two", googleEmail)];
        using var source = new CancellationTokenSource(); fake.CancelOnPageTwo = source;
        using (var scope = factory.Services.CreateScope())
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => scope.ServiceProvider.GetRequiredService<GoogleFormsImporter>().Sync(id, source.Token));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); Assert.Empty(await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).ToListAsync());
            Assert.Null((await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id)).Watermark);
        }
        fake.CancelOnPageTwo = null;
        Assert.Equal(2, (await Sync(owner, id)).GetProperty("imported").GetInt32());
        Assert.Equal(2, (await Sync(owner, id)).GetProperty("unchanged").GetInt32());
    }

    private static string PrecisionTime() => DateTimeOffset.UtcNow.AddSeconds(1).UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);
    private async Task<JsonElement> Sync(HttpClient owner, Guid id) => await (await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>();
    private async Task<long> SeedLegacy(Guid registration, JsonElement payload, string state)
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var row = new GoogleImportedResponse
        {
            RegistrationId = registration, ResponseId = payload.GetProperty("responseId").GetString()!, ContentHash = GoogleFormsImporter.ResponseHash(payload),
            ProtectedResponse = scope.ServiceProvider.GetRequiredService<GoogleVault>().Protect(payload.GetRawText(), "form-response"), State = state,
            CreatedAt = DateTimeOffset.Parse(payload.GetProperty("createTime").GetString()!, System.Globalization.CultureInfo.InvariantCulture),
            SubmittedAt = DateTimeOffset.Parse(payload.GetProperty("lastSubmittedTime").GetString()!, System.Globalization.CultureInfo.InvariantCulture), ReceivedAt = DateTimeOffset.UtcNow, ProcessedAt = DateTimeOffset.UtcNow
        };
        db.Add(row); await db.SaveChangesAsync();
        db.Add(new GoogleResponseRevision { ResponseId = row.Id, ContentHash = row.ContentHash, ProtectedResponse = row.ProtectedResponse, SubmittedAt = row.SubmittedAt, ObservedAt = DateTimeOffset.UtcNow }); await db.SaveChangesAsync();
        return row.Id;
    }

    [Fact]
    public async Task FormsCanPauseWithoutRevokingGoogleIdentityOrHidingImportedHistory()
    {
        await using var paused = factory.WithWebHostBuilder(builder => builder.UseSetting("Google:FormsEnabled", "false"));
        using var operatorClient = paused.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await Login(operatorClient, admin);
        Assert.Equal(HttpStatusCode.OK, (await operatorClient.GetAsync("/api/admin/google/forms/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await operatorClient.GetAsync("/api/admin/google/forms/status")).StatusCode);
        var start = await Post(operatorClient, "/api/admin/google/forms/start", new { });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, start.StatusCode);
        Assert.Equal("google_forms_paused", (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Post(operatorClient, "/api/admin/google/forms/catalog/" + Guid.NewGuid() + "/sync", new { })).StatusCode);
        using var identityClient = paused.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await Login(identityClient, student);
        Assert.Equal(HttpStatusCode.OK, (await identityClient.GetAsync("/api/google/link")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(identityClient, "/api/google/link/start", new { })).StatusCode);
        Assert.False(fake.Revoked);
    }

    private sealed class Factory(string connection, string directory, GoogleFake fake, GoogleVault? existingVault = null) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test"); builder.UseSetting("ConnectionStrings:Database", connection);
            builder.UseSetting("Auth:KeysPath", Path.Combine(directory, "keys")); builder.UseSetting("Google:Enabled", "true");
            builder.UseSetting("GoogleLink:CredentialsPath", Path.Combine(directory, "link.json"));
            builder.UseSetting("GoogleFormsOwner:CredentialsPath", Path.Combine(directory, "owner.json"));
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IGoogleTransport>(); services.AddSingleton<IGoogleTransport>(fake);
                services.RemoveAll<GoogleVault>(); services.AddSingleton(existingVault ?? new GoogleVault(new EphemeralDataProtectionProvider()));
                var worker = services.Single(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(GoogleFormsWorker)); services.Remove(worker);
            });
        }
    }

    private sealed class GoogleFake : IGoogleTransport
    {
        public string FormId { get; set; } = "FICTICIO_" + Guid.NewGuid().ToString("N");
        public string Email { get; set; } = "";
        public bool Verified { get; set; } = true;
        public bool FailPageTwo { get; set; }
        public bool FailNextSecondPage { get; set; }
        public bool Revoked { get; private set; }
        public int SchemaVariant { get; set; }
        public int SnapshotReads { get; set; }
        public int ChangeSchemaOnSnapshotRead { get; set; }
        public List<string> ResponseRequests { get; } = [];
        public bool RepeatPageToken { get; set; }
        public int UnauthorizedGetsRemaining { get; set; }
        public int RefreshCalls { get; private set; }
        public CancellationTokenSource? CancelOnPageTwo { get; set; }
        public JsonElement[] Responses { get; set; } = [];
        public Task<GoogleCandidate> Exchange(GoogleClient client, string code, string verifier, string nonce, string purpose, CancellationToken cancellation) =>
            Task.FromResult(new GoogleCandidate(purpose == "owner" ? "FICTICIO_OWNER" : "FICTICIO_" + Email, Email, purpose == "owner" ? new("FICTICIO_ACCESS", "FICTICIO_REFRESH", DateTimeOffset.UtcNow.AddHours(1), "FICTICIO_OWNER", Email) : null));
        public Task<GoogleTokens> Refresh(GoogleClient client, GoogleTokens tokens, CancellationToken cancellation)
        { RefreshCalls++; return Task.FromResult(tokens with { ExpiresAt = DateTimeOffset.UtcNow.AddHours(1) }); }
        public Task Revoke(string token, CancellationToken cancellation) { Revoked = true; return Task.CompletedTask; }
        public Task<JsonElement> Get(string path, string token, CancellationToken cancellation)
        {
            if (UnauthorizedGetsRemaining > 0) { UnauthorizedGetsRemaining--; throw new GoogleIntegrationException("reauthorization_required"); }
            if (!path.Contains("/responses"))
            {
                SnapshotReads++; if (ChangeSchemaOnSnapshotRead > 0 && SnapshotReads >= ChangeSchemaOnSnapshotRead) SchemaVariant = 1;
                return Task.FromResult(JsonSerializer.SerializeToElement(new { formId = FormId, settings = new { emailCollectionType = Verified ? "VERIFIED" : "RESPONDER_INPUT" }, items = Enumerable.Range(1, 5).Select(i => new { questionItem = new { question = new { questionId = "q" + i + (SchemaVariant == 0 ? "" : "-v2"), required = true, textQuestion = new { } } } }) }));
            }
            ResponseRequests.Add(path);
            var query = QueryHelpers.ParseQuery(new Uri("https://forms.googleapis.com" + path).Query);
            var page = query.TryGetValue("pageToken", out var cursor) ? int.Parse(cursor!) : 0;
            if (page > 0 && CancelOnPageTwo is not null) { CancelOnPageTwo.Cancel(); cancellation.ThrowIfCancellationRequested(); }
            if (page > 0 && (FailPageTwo || FailNextSecondPage))
            {
                FailNextSecondPage = false;
                throw new GoogleIntegrationException("provider_unavailable");
            }
            return Task.FromResult(JsonSerializer.SerializeToElement(new { responses = Responses.Skip(page).Take(1), nextPageToken = RepeatPageToken ? "1" : page + 1 < Responses.Length ? (page + 1).ToString() : "" }));
        }
        public JsonElement Response(string id, string email, DateTimeOffset? time = null)
        {
            var instant = (time ?? DateTimeOffset.UtcNow).UtcDateTime.ToString("O");
            return ResponseAt(id, email, instant, instant);
        }
        public JsonElement ResponseAt(string id, string email, string created, string submitted, string value = "FICTICIO") =>
            JsonSerializer.SerializeToElement(new { responseId = id, respondentEmail = email, createTime = created, lastSubmittedTime = submitted, answers = Enumerable.Range(1, 5).ToDictionary(i => "q" + i, i => new { textAnswers = new { answers = new[] { new { value } } } }) });
    }
}
