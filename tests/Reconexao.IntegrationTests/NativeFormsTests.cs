using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class NativeFormsTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "reconexao-native-" + Guid.NewGuid().ToString("N"));
    private readonly string password = "FICTICIO-Aa1!" + Guid.NewGuid().ToString("N");
    private readonly Clock clock = new();
    private Factory factory = null!;
    private AppUser admin = null!, student = null!, other = null!;
    private HttpClient owner = null!, learner = null!, learnerB = null!;
    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION") ?? throw new InvalidOperationException("Execute local test.");
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host != "127.0.0.1" || target.Port != 55433 || target.Database != "reconexao_test" || target.Username != "reconexao_test_app") throw new InvalidOperationException("Somente Test descartável.");
        factory = new(connection, directory, clock);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); await db.Database.MigrateAsync();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        admin = await Create("admin"); student = await Create("aluno"); other = await Create("aluno");
        owner = Client(); learner = Client(); learnerB = Client();
        await Login(owner, admin); await Login(learner, student); await Login(learnerB, other);
        async Task<AppUser> Create(string role)
        {
            var email = "native-" + Guid.NewGuid().ToString("N") + "@example.test";
            var user = new AppUser { Email = email, UserName = email, Role = role };
            Assert.True((await manager.CreateAsync(user, password)).Succeeded); return user;
        }
    }
    public async Task DisposeAsync()
    {
        owner.Dispose(); learner.Dispose(); learnerB.Dispose();
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var users = new[] { admin.Id, student.Id, other.Id };
        var forms = db.Set<NativeFormVersion>().Where(f => f.CreatedBy == admin.Id);
        var activities = await forms.Select(f => f.ActivityId).Distinct().ToListAsync();
        await db.Set<PointAward>().Where(x => users.Contains(x.UserId)).ExecuteDeleteAsync();
        await db.Set<ActivityCompletion>().Where(x => users.Contains(x.UserId)).ExecuteDeleteAsync();
        await db.Set<NativeSubmission>().Where(x => users.Contains(x.UserId) || forms.Any(f => f.Id == x.FormVersionId)).ExecuteDeleteAsync();
        await db.Set<NativeFormAudit>().Where(x => x.ActorId == admin.Id).ExecuteDeleteAsync();
        await forms.ExecuteDeleteAsync();
        await db.Set<CourseModule>().Where(x => cleanupModules.Contains(x.Id)).ExecuteDeleteAsync();
        var archivedForms = db.Set<LegacyFormVersion>().Where(x => x.RegisteredBy == admin.Id);
        var archivedResponses = db.Set<LegacyImportedResponse>().Where(x => archivedForms.Any(f => f.Id == x.RegistrationId));
        await db.Set<LegacyResponseRevision>().Where(x => archivedResponses.Any(r => r.Id == x.ResponseId)).ExecuteDeleteAsync();
        await archivedResponses.ExecuteDeleteAsync(); await archivedForms.ExecuteDeleteAsync();
        await db.Set<ActivityDefinition>().Where(x => activities.Contains(x.ActivityId) && !db.Set<LegacyFormVersion>().Any(f => f.ActivityId == x.ActivityId)).ExecuteDeleteAsync();
        await db.Set<LearningGrant>().Where(x => users.Contains(x.StudentId)).ExecuteDeleteAsync();
        await db.Set<LegacyActivityAudit>().Where(x => x.ActorId != null && users.Contains(x.ActorId)).ExecuteDeleteAsync();
        await db.Users.Where(x => users.Contains(x.Id)).ExecuteDeleteAsync();
        await factory.DisposeAsync();
        var full = Path.GetFullPath(directory); if (!full.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Temporário inválido.");
        if (Directory.Exists(full)) Directory.Delete(full, true);
    }
    private HttpClient Client() => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private async Task Login(HttpClient client, AppUser user) => Assert.Equal(HttpStatusCode.OK, (await Post(client, "/api/auth/login", new { user.Email, password })).StatusCode);
    private static async Task<HttpResponseMessage> Post(HttpClient client, string route, object input)
    {
        var csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(input) };
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString()); return await client.SendAsync(request);
    }
    private static NativeContent Content(int count = 1) => new("FICTICIO instrumento", "Exclusivo para teste", true, Enumerable.Range(1, count).Select(i => new NativeQuestion("q" + i, "FICTICIO pergunta " + i, "short", true, [])).ToArray());
    private async Task<JsonElement> Create(string kind, NativeContent? content = null, DateOnly? day = null, string? activity = null)
    {
        var response = await Post(owner, "/api/admin/native-forms", new NativeFormInput(activity ?? "native-" + Guid.NewGuid().ToString("N"), kind, content ?? Content(), DayDate: day));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode); return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    private async Task<JsonElement> Action(JsonElement form, string action)
    {
        var response = await Post(owner, $"/api/admin/native-forms/{form.GetProperty("id").GetGuid()}/{action}", new { revision = form.GetProperty("revision").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode); return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    private static Dictionary<string, string[]> Answers(int count = 1, string value = "FICTICIO") => Enumerable.Range(1, count).ToDictionary(i => "q" + i, _ => new[] { value });
    private static string Route(JsonElement form) => "/api/student/native-forms/" + form.GetProperty("id").GetGuid();
    private async Task<JsonElement> Initial()
    {
        var f = await Action(await Create("initial"), "publish");
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode); return f;
    }
    private async Task Grant()
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        db.Add(new LearningGrant { Id = Guid.NewGuid(), StudentId = student.Id, GrantedBy = admin.Id, Reason = "FICTICIO", StartsAt = clock.Now.AddDays(-1), EndsAt = clock.Now.AddYears(2) }); await db.SaveChangesAsync();
    }
    [Fact]
    public async Task NativeInitialPreservesGateDraftsIdorAndAtomicLedger()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync("/api/pontos/meus")).StatusCode);
        var common = await Action(await Create("common"), "publish");
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync(Route(common))).StatusCode);
        var f = await Action(await Create("initial"), "publish");
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, "/api/admin/native-forms", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await learner.PostAsJsonAsync(Route(f) + "/draft", new NativeAnswerInput(0, Answers()))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(f) + "/draft", new NativeAnswerInput(0, Answers()))).StatusCode);
        var detail = await learner.GetFromJsonAsync<JsonElement>(Route(f)); Assert.Equal("FICTICIO", detail.GetProperty("answers").GetProperty("q1")[0].GetString());
        var otherDetail = await learnerB.GetFromJsonAsync<JsonElement>(Route(f)); Assert.Empty(otherDetail.GetProperty("answers").EnumerateObject());
        Assert.Equal(HttpStatusCode.Conflict, (await Post(learner, Route(f) + "/draft", new NativeAnswerInput(0, Answers()))).StatusCode);
        var sends = await Task.WhenAll(Post(learner, Route(f) + "/submit", new NativeAnswerInput(1, Answers())), Post(learner, Route(f) + "/submit", new NativeAnswerInput(1, Answers())));
        Assert.All(sends, x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, Answers(value: "changed")))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(learner, Route(f) + "/draft", new NativeAnswerInput(2, Answers()))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await learner.GetAsync("/api/pontos/meus")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await learnerB.GetAsync("/api/pontos/meus")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync("/api/admin/native-forms/" + f.GetProperty("id").GetGuid() + "/responses")).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        Assert.Single(await db.Set<ActivityCompletion>().Where(x => x.UserId == student.Id).ToListAsync());
        Assert.Equal(10, await db.Set<PointAward>().Where(x => x.UserId == student.Id).SumAsync(x => x.Points));
        var submission = await db.Set<NativeSubmission>().SingleAsync(x => x.UserId == student.Id); Assert.DoesNotContain("FICTICIO", submission.ProtectedAnswers);
    }
    [Fact]
    public async Task PublishedImmutableNewVersionPinsDraftAndDoesNotReopenCompletedActivity()
    {
        await Initial(); await Grant();
        var original = await Action(await Create("common"), "publish");
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(original) + "/draft", new NativeAnswerInput(0, Answers()))).StatusCode);
        var draft = await Action(original, "new-version"); var newer = await Action(draft, "publish");
        Assert.Equal(HttpStatusCode.OK, (await learner.GetAsync(Route(original))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(original) + "/submit", new NativeAnswerInput(1, Answers()))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, Route(newer) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        var save = new NativeFormInput(original.GetProperty("activityId").GetString()!, "common", Content(), original.GetProperty("revision").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, "/api/admin/native-forms/" + original.GetProperty("id").GetGuid() + "/save", save)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, "/api/admin/native-forms/" + original.GetProperty("id").GetGuid() + "/delete", new { revision = original.GetProperty("revision").GetInt32() })).StatusCode);
        var copied = await Action(original, "duplicate"); Assert.NotEqual(original.GetProperty("activityId").GetString(), copied.GetProperty("activityId").GetString());
        await Action(newer, "archive");
        using var scope = factory.Services.CreateScope(); Assert.Equal(20, await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<PointAward>().Where(x => x.UserId == student.Id).SumAsync(x => x.Points));
    }
    [Fact]
    public async Task DayAndFollowupEnforceCalendarAtServerAndDailyUniqueKey()
    {
        await Initial();
        DateTimeOffset due;
        using (var scope = factory.Services.CreateScope()) due = EntryPolicy.FollowUpAvailableAt((await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<ActivityCompletion>().SingleAsync(x => x.UserId == student.Id && x.Kind == "initial")).SubmittedAt)!.Value;
        var followup = await Action(await Create("followup"), "publish");
        clock.Now = due.AddTicks(-1); await Login(learner, student); await Login(owner, admin); Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, Route(followup) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        clock.Now = due; Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(followup) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.Now, TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")).DateTime);
        var invalid = await Create("day", Content(4), day); Assert.Equal(HttpStatusCode.BadRequest, (await Post(owner, "/api/admin/native-forms/" + invalid.GetProperty("id").GetGuid() + "/publish", new { revision = 1 })).StatusCode);
        var first = await Action(await Create("day", Content(5), day), "publish"); var second = await Action(await Create("day", Content(5), day), "publish");
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(first) + "/submit", new NativeAnswerInput(0, Answers(5)))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, Route(second) + "/submit", new NativeAnswerInput(0, Answers(5)))).StatusCode);
        clock.Now = new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(-3)).ToUniversalTime(); await Login(learner, student);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync(Route(second))).StatusCode);
    }
    [Fact]
    public async Task SimulationAndSafeCsvHaveNoExtraOfficialEffects()
    {
        var f = await Action(await Create("initial"), "publish");
        var id = f.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, $"/api/admin/native-forms/{id}/simulate", new NativeAnswerInput(2, Answers()))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, []))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, Answers(value: "=HYPERLINK(\"evil\")")))).StatusCode);
        var csv = await owner.GetStringAsync($"/api/admin/native-forms/{id}/export"); Assert.Contains("'=HYPERLINK", csv);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        Assert.Single(await db.Set<NativeSubmission>().Where(x => x.FormVersionId == id).ToListAsync());
        Assert.Single(await db.Set<NativeFormAudit>().Where(x => x.FormVersionId == id && x.Action == "csv_exported").ToListAsync());
    }
    [Fact]
    public async Task ArchivedCompletionStillUnlocksGateAndPreventsNativeDuplicateWithoutBackfill()
    {
        var activity = "native-archive-" + Guid.NewGuid().ToString("N");
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        await EntryTestFixtures.InitialCompletion(db, student.Id, admin.Id, activity, clock.Now.AddDays(-31));
        var f = await Action(await Create("initial", activity: activity), "publish");
        Assert.Equal(HttpStatusCode.OK, (await learner.GetAsync("/api/pontos/meus")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        Assert.Single(await db.Set<ActivityCompletion>().Where(x => x.UserId == student.Id).ToListAsync());
        Assert.Empty(await db.Set<PointAward>().Where(x => x.UserId == student.Id).ToListAsync());
        Assert.Single(await db.Set<LegacyImportedResponse>().Where(x => x.RegistrationId == db.Set<LegacyFormVersion>().Where(v => v.ActivityId == activity).Select(v => v.Id).First()).ToListAsync());
    }
    [Fact]
    public async Task ArchivedUnlinkedResponseRemainsPendingWhileNativeInitialConcludes()
    {
        var activity = "native-pending-" + Guid.NewGuid().ToString("N");
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        db.Add(new ActivityDefinition { ActivityId = activity, Kind = "initial" });
        var archived = new LegacyFormVersion { Id = Guid.NewGuid(), ActivityId = activity, Kind = "initial", Version = 1, FormId = "FICTICIO_" + Guid.NewGuid().ToString("N"), Snapshot = "FICTICIO_SNAPSHOT", SnapshotHash = "FICTICIO_HASH", Status = "active", RegisteredBy = admin.Id, RegisteredAt = clock.Now.AddYears(-1), NextSyncAt = clock.Now };
        db.Add(archived); await db.SaveChangesAsync();
        var response = new LegacyImportedResponse { RegistrationId = archived.Id, ResponseId = "FICTICIO_PENDING", ContentHash = "FICTICIO_HASH", ProtectedResponse = "FICTICIO_ARCHIVED_CIPHERTEXT", State = "unlinked", CreatedAt = clock.Now.AddMonths(-1), SubmittedAt = clock.Now.AddMonths(-1), ReceivedAt = clock.Now.AddMonths(-1), ProcessedAt = clock.Now.AddMonths(-1) };
        db.Add(response); await db.SaveChangesAsync();
        await db.Entry(response).ReloadAsync(); var before = JsonSerializer.Serialize(response);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync("/api/pontos/meus")).StatusCode);
        var f = await Action(await Create("initial", activity: activity), "publish");
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        await db.Entry(response).ReloadAsync(); Assert.Equal(before, JsonSerializer.Serialize(response));
        Assert.Equal(10, await db.Set<PointAward>().Where(x => x.UserId == student.Id).SumAsync(x => x.Points));
        var next = await Action(f, "new-version"); next = await Action(next, "publish");
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, Route(next) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        Assert.Single(await db.Set<ActivityCompletion>().Where(x => x.UserId == student.Id).ToListAsync());
    }

    [Fact]
    public async Task LedgerFailureRollsBackAnswerCompletionAndPointsThenRetrySucceeds()
    {
        await Initial(); await Grant(); var f = await Action(await Create("common"), "publish"); var id = f.GetProperty("id").GetGuid();
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"PointAwards\" ADD CONSTRAINT \"CK_FICTICIO_NATIVE_ROLLBACK\" CHECK (\"Kind\" <> 'common') NOT VALID");
        try { Assert.Equal(HttpStatusCode.InternalServerError, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode); }
        finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"PointAwards\" DROP CONSTRAINT \"CK_FICTICIO_NATIVE_ROLLBACK\""); }
        Assert.False(await db.Set<NativeSubmission>().AnyAsync(x => x.FormVersionId == id));
        Assert.False(await db.Set<ActivityCompletion>().AnyAsync(x => x.ActivityId == f.GetProperty("activityId").GetString()));
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
    }
    [Fact]
    public async Task ThreeFmNativePublishesValidConfigurationAndStoresOwnImmutableResult()
    {
        await Initial(); await Grant();
        var definition = NativeFormsThreeFmFixtures.Definition();
        var content = new NativeContent("3FM FICTICIO", "Somente teste", true, definition.Questions.Select(q => new NativeQuestion(q.QuestionId, "FICTICIO " + q.QuestionId, "single", true, q.Options.Select(o => new NativeOption(o.Value, o.Value, o.Score)).ToArray(), Dimension: q.Dimension, Pillar: q.Pillar, Weight: q.Weight, Reverse: q.Reverse)).ToArray(), definition.Dimensions);
        var f = await Action(await Create("threefm", content), "publish");
        var answers = NativeFormsThreeFmFixtures.Answers(_ => 4).ToDictionary(x => x.Key, x => new[] { x.Value });
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, answers.Where(x => x.Key != "q40").ToDictionary()))).StatusCode);
        var submitted = await Post(learner, Route(f) + "/submit", new NativeAnswerInput(0, answers)); Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        var result = (await submitted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("result"); Assert.Equal(100m, result.GetProperty("general").GetProperty("percent").GetDecimal());
        var own = await learner.GetFromJsonAsync<JsonElement>("/api/student/native-forms/results"); Assert.Single(own.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await learnerB.GetAsync("/api/student/native-forms/results")).StatusCode);
        var summary = await learner.GetFromJsonAsync<JsonElement>(Route(f)); Assert.True(summary.GetProperty("completed").GetBoolean()); Assert.Empty(summary.GetProperty("answers").EnumerateObject());
        var draft = await Action(f, "new-version"); await Action(draft, "publish");
        var same = await learner.GetFromJsonAsync<JsonElement>("/api/student/native-forms/results"); Assert.Equal(result.GetRawText(), same.GetProperty("items")[0].GetProperty("result").GetRawText());
    }
    [Fact]
    public async Task ReviewCorrectionsProtectDraftMetadataNormalizeOffsetsAndReleaseUnusedInitialIdentity()
    {
        var disposable = await Create("initial");
        Assert.Equal(HttpStatusCode.NoContent, (await Post(owner, "/api/admin/native-forms/" + disposable.GetProperty("id").GetGuid() + "/delete", new { revision = 1 })).StatusCode);
        var initial = await Create("initial");
        var starts = clock.Now.AddDays(-1).ToOffset(TimeSpan.FromHours(-3));
        var save = new NativeFormInput(initial.GetProperty("activityId").GetString()!, "initial", Content(), 1, OpensAt: starts, ClosesAt: starts.AddYears(1));
        var saved = await Post(owner, "/api/admin/native-forms/" + initial.GetProperty("id").GetGuid() + "/save", save);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        var published = await Action((await saved.Content.ReadFromJsonAsync<JsonElement>()), "publish");
        var entry = await learner.GetFromJsonAsync<JsonElement>("/api/student/entry");
        Assert.Equal(published.GetProperty("id").GetGuid(), entry.GetProperty("nativeInitial").GetProperty("id").GetGuid());
        Assert.True(entry.GetProperty("nativeInitial").GetProperty("available").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, Route(published) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        var draft = await Action(published, "new-version");
        Assert.Equal(HttpStatusCode.NotFound, (await learner.GetAsync(Route(draft))).StatusCode);
    }
    [Fact]
    public async Task NativeExerciseAppearsInPublishedCatalogAndHiddenModuleDeniesDirectSubmission()
    {
        await Initial(); await Grant();
        var moduleResponse = await Post(owner, "/api/admin/catalog/modules", new { level = 1, title = "FICTICIO native module", description = "", position = 0, published = true });
        Assert.Equal(HttpStatusCode.OK, moduleResponse.StatusCode);
        var moduleId = (await moduleResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        try
        {
            var create = await Post(owner, "/api/admin/native-forms", new NativeFormInput("native-linked-" + Guid.NewGuid().ToString("N"), "common", Content(), ModuleId: moduleId));
            Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            var form = await Action(await create.Content.ReadFromJsonAsync<JsonElement>(), "publish");
            var catalog = await learner.GetFromJsonAsync<JsonElement>("/api/student/catalog");
            Assert.Contains(catalog.GetProperty("nativeExercises").EnumerateArray(), item => item.GetProperty("id").GetGuid() == form.GetProperty("id").GetGuid());
            Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/catalog/modules", new { id = moduleId, level = 1, title = "FICTICIO native module", description = "", position = 0, published = false })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, Route(form) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        }
        finally
        {
            using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            // Owned module is removed after native forms in the fixture teardown.
            cleanupModules.Add(moduleId);
        }
    }
    [Fact]
    public async Task StudentListHidesOutOfLevelExercisesAndSubmitReportsAwardedPointsOnce()
    {
        // Homologação 14/12/2026: a lista do aluno expunha títulos de exercícios do Reconexão II ocultos no catálogo.
        await Initial(); await Grant();
        var levelTwo = await Post(owner, "/api/admin/catalog/modules", new { level = 2, title = "FICTICIO nivel II", description = "", position = 0, published = true });
        Assert.Equal(HttpStatusCode.OK, levelTwo.StatusCode);
        var moduleId = (await levelTwo.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(); cleanupModules.Add(moduleId);
        var hidden = await Action(await (await Post(owner, "/api/admin/native-forms", new NativeFormInput("native-level2-" + Guid.NewGuid().ToString("N"), "common", Content(), ModuleId: moduleId))).Content.ReadFromJsonAsync<JsonElement>(), "publish");
        var visible = await Action(await Create("common"), "publish");
        var list = (await learner.GetFromJsonAsync<JsonElement>("/api/student/native-forms")).GetProperty("items").EnumerateArray().Select(x => x.GetProperty("id").GetGuid()).ToList();
        Assert.DoesNotContain(hidden.GetProperty("id").GetGuid(), list);
        Assert.Contains(visible.GetProperty("id").GetGuid(), list);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, Route(hidden) + "/submit", new NativeAnswerInput(0, Answers()))).StatusCode);
        var first = await (await Post(learner, Route(visible) + "/submit", new NativeAnswerInput(0, Answers()))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(10, first.GetProperty("pointsAwarded").GetInt32());
        var replay = await (await Post(learner, Route(visible) + "/submit", new NativeAnswerInput(0, Answers()))).Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(replay.TryGetProperty("pointsAwarded", out var again) && again.GetInt32() > 0);
    }
    private readonly List<Guid> cleanupModules = [];
    private sealed class Clock : TimeProvider { public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class Factory(string connection, string directory, Clock clock) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test"); builder.UseSetting("ConnectionStrings:Database", connection); builder.UseSetting("Auth:KeysPath", Path.Combine(directory, "keys")); builder.UseSetting("NativeForms:AllowSyntheticPublication", "true");
            builder.ConfigureLogging(x => x.ClearProviders()); builder.ConfigureServices(s => { s.RemoveAll<TimeProvider>(); s.AddSingleton<TimeProvider>(clock); });
        }
    }
}
