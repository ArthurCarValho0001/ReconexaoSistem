using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "reconexao-entry-" + Guid.NewGuid().ToString("N"));
    private readonly string password = "Ficticia-Aa1!" + Guid.NewGuid().ToString("N");
    private readonly TestClock clock = new();
    private Factory factory = null!;
    private AppUser student = null!;
    private AppUser other = null!;
    private AppUser admin = null!;
    private readonly List<Guid> createdModules = [];
    private readonly List<Guid> createdClasses = [];
    private readonly List<Guid> createdMeetings = [];
    private readonly List<Guid> createdPurchases = [];

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION") ?? throw new InvalidOperationException("Execute comando local test.");
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host != "127.0.0.1" || target.Port != 55433 || target.Database != "reconexao_test" || target.Username != "reconexao_test_app") throw new InvalidOperationException("Somente banco Test isolado.");
        factory = new Factory(connection, directory, clock);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); await db.Database.MigrateAsync();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        student = await Create("aluno"); other = await Create("aluno"); admin = await Create("admin");
        async Task<AppUser> Create(string role)
        {
            var email = "entry-" + Guid.NewGuid().ToString("N") + "@example.test"; var user = new AppUser { UserName = email, Email = email, Role = role };
            Assert.True((await manager.CreateAsync(user, password)).Succeeded); return user;
        }
    }
    public async Task DisposeAsync()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var users = new[] { student.Id, other.Id, admin.Id };
            var ownedInvitations = db.Set<PurchaseActivationInvitation>().Where(invite => createdPurchases.Contains(invite.OrderId));
            await db.Set<NotificationEmail>().Where(row => (row.StudentId != null && users.Contains(row.StudentId)) ||
                ownedInvitations.Any(invite => invite.Id == row.InvitationId)).ExecuteDeleteAsync();
            await db.Set<PointAward>().Where(row => row.Kind == "community" && users.Contains(row.UserId)).ExecuteDeleteAsync();
            await db.Set<PointAward>().Where(row => row.MeetingId != null && createdMeetings.Contains(row.MeetingId.Value)).ExecuteDeleteAsync();
            await db.Set<LearningNotice>().Where(row => row.MeetingId != null && createdMeetings.Contains(row.MeetingId.Value)).ExecuteDeleteAsync();
            await db.Set<LearningMeeting>().Where(row => createdMeetings.Contains(row.Id)).ExecuteDeleteAsync();
            await db.Set<ClassEnrollment>().Where(row => createdClasses.Contains(row.ClassId)).ExecuteDeleteAsync();
            await db.Set<LearningClass>().Where(row => createdClasses.Contains(row.Id)).ExecuteDeleteAsync();
            var forms = await db.Set<LegacyFormVersion>().Where(x => x.RegisteredBy == admin.Id).Select(x => x.Id).ToListAsync();
            await EntryTestFixtures.RemoveOwned(db, users, forms);
            await db.Set<CourseLesson>().Where(row => createdModules.Contains(row.ModuleId)).ExecuteDeleteAsync();
            await db.Set<CourseMaterial>().Where(row => createdModules.Contains(row.ModuleId)).ExecuteDeleteAsync();
            await db.Set<CourseModule>().Where(row => createdModules.Contains(row.Id)).ExecuteDeleteAsync();
            await db.Set<LearningGrant>().Where(row => users.Contains(row.StudentId) && row.GrantedBy == admin.Id).ExecuteDeleteAsync();
            await db.Set<PaymentEvent>().Where(row => createdPurchases.Contains(row.OrderId)).ExecuteDeleteAsync();
            await db.Set<PurchaseOrder>().Where(row => createdPurchases.Contains(row.Id)).ExecuteDeleteAsync();
            await db.Set<LegacyActivityAudit>().Where(x => x.ActorId != null && users.Contains(x.ActorId)).ExecuteDeleteAsync();
            await db.Reports.Where(x => users.Contains(x.AuthorId)).ExecuteDeleteAsync(); await db.Users.Where(x => users.Contains(x.Id)).ExecuteDeleteAsync();
        }
        await factory.DisposeAsync();
        var full = Path.GetFullPath(directory); var temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(temporary, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Temporário inválido.");
        if (Directory.Exists(full)) Directory.Delete(full, true);
    }
    private HttpClient Client(WebApplicationFactory<Program>? source = null) => (source ?? factory).CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private async Task Login(HttpClient client, AppUser user) => Assert.Equal(HttpStatusCode.OK, (await Post(client, "/api/auth/login", new { email = user.Email, password })).StatusCode);
    private static async Task<HttpResponseMessage> Post(HttpClient client, string route, object body)
    {
        var csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf"); using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString()); return await client.SendAsync(request);
    }
    private async Task<(Guid Id, string Activity, string Form)> Initial(HttpClient owner, DateTimeOffset instant)
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var activity = "native-entry-" + Guid.NewGuid().ToString("N");
        var content = new NativeContent("FICTICIO inicial", "Somente fixture Test", true, [new NativeQuestion("q1", "FICTICIO", "short", true, [])]);
        db.Add(new ActivityDefinition { ActivityId = activity, Kind = "initial" });
        var form = new NativeFormVersion { Id = Guid.NewGuid(), ActivityId = activity, Kind = "initial", Version = 1, Revision = 1, Status = "published", Content = JsonSerializer.Serialize(content, NativeFormsModel.Json), CreatedBy = admin.Id, CreatedAt = instant.AddDays(-1) };
        db.Add(form); var submission = new NativeSubmission { Id = Guid.NewGuid(), FormVersionId = form.Id, UserId = student.Id, ProtectedAnswers = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>().CreateProtector("Reconexao.NativeForms.v1").Protect("{\"q1\":[\"FICTICIO\"]}"), Revision = 1, SubmittedAt = instant, UpdatedAt = instant };
        db.Add(submission); await db.SaveChangesAsync();
        var completion = new ActivityCompletion { UserId = student.Id, ActivityId = activity, Kind = "initial", NativeSubmissionId = submission.Id, SubmittedAt = instant, AcceptedAt = instant };
        db.Add(completion); await db.SaveChangesAsync();
        db.Add(new PointAward { UserId = student.Id, Kind = "initial", EventKey = activity, CompletionId = completion.Id, Points = 10, GrantedAt = instant }); await db.SaveChangesAsync();
        return (form.Id, activity, "");
    }
    private async Task<List<ActivityCompletion>> Facts()
    {
        using var scope = factory.Services.CreateScope(); return await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<ActivityCompletion>().AsNoTracking().Where(x => x.UserId == student.Id).ToListAsync();
    }

    [Fact]
    public async Task ManualAccessIsIdempotentAndCatalogUsesLevelPublicationAndExpiry()
    {
        using var owner = Client();
        using var learner = Client();
        await Login(owner, admin);
        await Login(learner, student);
        await Initial(owner, clock.Now.AddMinutes(-1));
        await AssertCatalogAccessRequired(learner);
        var grant = new { requestId = Guid.NewGuid(), email = student.Email, reason = "FICTICIO teste" };
        const string manualAccess = "/api/admin/learning/access/manual";
        using var issued = await Post(owner, manualAccess, grant);
        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        var period = await issued.Content.ReadFromJsonAsync<JsonElement>();
        clock.Now = clock.Now.AddMonths(6);
        using var expiredSession = await Post(owner, manualAccess, grant);
        Assert.Equal(HttpStatusCode.Unauthorized, expiredSession.StatusCode);
        await Login(owner, admin);
        await Login(learner, student);

        using var retry = await Post(owner, manualAccess, grant);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal("application/json", retry.Content.Headers.ContentType?.MediaType);
        var repeatedPeriod = await retry.Content.ReadFromJsonAsync<JsonElement>();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var dueDates = await db.Database.SqlQuery<DateTimeOffset>($"""
                SELECT "DueAt" AS "Value" FROM "AccessNoticeSchedule" WHERE "GrantId" = {grant.requestId}
                """).OrderBy(date => date).ToListAsync();
            var end = period.GetProperty("endsAt").GetDateTimeOffset();
            var brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
            Assert.Equal(2, dueDates.Count);
            Assert.Equal(TimeZoneInfo.ConvertTime(end, brasilia).Date.AddDays(-60),
                TimeZoneInfo.ConvertTime(dueDates[0], brasilia).DateTime);
            Assert.Equal(end, dueDates[1]);
        }
        Assert.Equal(period.GetProperty("id").GetGuid(), repeatedPeriod.GetProperty("id").GetGuid());
        Assert.Equal(period.GetProperty("startsAt").GetDateTimeOffset(), repeatedPeriod.GetProperty("startsAt").GetDateTimeOffset());
        Assert.Equal(period.GetProperty("endsAt").GetDateTimeOffset(), repeatedPeriod.GetProperty("endsAt").GetDateTimeOffset());

        var published = await AddModule(owner, 1, true);
        var draft = await AddModule(owner, 1, false);
        var levelTwo = await AddModule(owner, 2, true);
        var lesson = await Post(owner, "/api/admin/catalog/lessons", new
        {
            moduleId = published, title = "FICTICIO rascunho", description = "", position = 1, published = false, archived = false
        });
        Assert.Equal(HttpStatusCode.OK, lesson.StatusCode);
        var catalog = await learner.GetFromJsonAsync<JsonElement>("/api/student/catalog");
        var modules = catalog.GetProperty("modules").EnumerateArray().Select(row => row.GetProperty("id").GetGuid()).ToArray();
        Assert.Contains(published, modules);
        Assert.DoesNotContain(draft, modules);
        Assert.DoesNotContain(levelTwo, modules);
        Assert.DoesNotContain(catalog.GetProperty("lessons").EnumerateArray(), row => row.GetProperty("moduleId").GetGuid() == published);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync("/api/admin/ranking")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/admin/ranking")).StatusCode);

        clock.Now = period.GetProperty("endsAt").GetDateTimeOffset();
        await Login(learner, student);
        await AssertCatalogAccessRequired(learner);
        var access = await learner.GetFromJsonAsync<JsonElement>("/api/student/learning/access");
        Assert.Equal("expired", access.GetProperty("warning").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, "/api/student/community/open", new { })).StatusCode);
        await Login(owner, admin);
        var expirations = await owner.GetFromJsonAsync<JsonElement>("/api/admin/learning/access/expirations?page=1");
        Assert.Contains(expirations.GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("email").GetString() == student.Email && item.GetProperty("expired").GetBoolean());
    }

    [Fact]
    public async Task DashboardDistinguishesUnknownLoginAndThirtyDayBoundary()
    {
        using var learner = Client();
        using var owner = Client();
        clock.Now = new DateTimeOffset(2026, 10, 1, 15, 0, 0, TimeSpan.Zero);
        await Login(owner, admin);
        const string path = "/api/admin/dashboard";
        var before = await owner.GetFromJsonAsync<JsonElement>(path);
        await Login(learner, student);
        var after = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.Equal(before.GetProperty("unknownLastLogin").GetInt32() - 1, after.GetProperty("unknownLastLogin").GetInt32());
        clock.Now = clock.Now.AddDays(30).AddSeconds(-1);
        await Login(owner, admin);
        var early = await owner.GetFromJsonAsync<JsonElement>(path);
        clock.Now = clock.Now.AddSeconds(1);
        var boundary = await owner.GetFromJsonAsync<JsonElement>(path);
        Assert.True(boundary.GetProperty("lastLoginAtLeast30DaysAgo").GetInt32() > early.GetProperty("lastLoginAtLeast30DaysAgo").GetInt32());
    }

    private static async Task AssertCatalogAccessRequired(HttpClient learner)
    {
        using var catalog = await learner.GetAsync("/api/student/catalog");
        Assert.Equal(HttpStatusCode.Forbidden, catalog.StatusCode);
        var result = await catalog.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("access_required", result.GetProperty("status").GetString());
    }

    [Fact]
    public async Task CommunityClickRequiresAvailableInviteAndCreditsOnceAcrossLinkChanges()
    {
        using var owner = Client();
        using var learner = Client();
        await Login(owner, admin);
        await Login(learner, student);
        var settings = await owner.GetFromJsonAsync<JsonElement>("/api/admin/community");
        var previous = settings.GetProperty("inviteUrl").GetString() ?? "";
        const string open = "/api/student/community/open";
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, open, new { })).StatusCode);
            await Initial(owner, clock.Now.AddMinutes(-1));
            Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/learning/access/manual",
                new { requestId = Guid.NewGuid(), email = student.Email, reason = "Fixture comunidade" })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/community", new { inviteUrl = "" })).StatusCode);
            var missing = await (await Post(learner, open, new { })).Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(JsonValueKind.Null, missing.GetProperty("inviteUrl").ValueKind);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var awards = db.Set<PointAward>().Where(row => row.UserId == student.Id && row.Kind == "community");
            Assert.False(await awards.AnyAsync());
            foreach (var code in new[] { "FicticioA", "FicticioB" })
            {
                var url = "https://chat.whatsapp.com/" + code;
                Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/community", new { inviteUrl = url })).StatusCode);
                var attempt = await Post(learner, open, new { });
                Assert.Equal(HttpStatusCode.OK, attempt.StatusCode);
                Assert.Equal(url, (await attempt.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("inviteUrl").GetString());
            }
            Assert.Equal(10, (await awards.SingleAsync()).Points);
        }
        finally
        {
            await Post(owner, "/api/admin/community", new { inviteUrl = previous });
        }
    }

    [Fact]
    public async Task ConcurrentAdminAllocationKeepsTheLastVacancyAndBlocksCapacityBelowCurrent()
    {
        using var owner = Client();
        await Login(owner, admin);
        var response = await Post(owner, "/api/admin/classes", new { name = "FICTICIO turma", capacity = 1 });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        createdClasses.Add(id);
        var route = $"/api/admin/classes/{id}/allocate";
        var attempts = await Task.WhenAll(Post(owner, route, new { email = student.Email }), Post(owner, route, new { email = other.Email }));
        Assert.Single(attempts, item => item.StatusCode == HttpStatusCode.OK);
        Assert.Single(attempts, item => item.StatusCode == HttpStatusCode.Conflict);
        var winner = attempts[0].StatusCode == HttpStatusCode.OK ? student.Email : other.Email;
        var remaining = attempts[0].StatusCode == HttpStatusCode.OK ? other.Email : student.Email;
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, route, new { email = winner })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/classes", new { id, name = "FICTICIO turma", capacity = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, route, new { email = remaining })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, "/api/admin/classes", new { id, name = "FICTICIO turma", capacity = 1 })).StatusCode);
        var roster = await owner.GetFromJsonAsync<JsonElement>($"/api/admin/classes/{id}/enrollments?page=0");
        Assert.Equal(new[] { winner, remaining }.Order(), roster.GetProperty("items").EnumerateArray()
            .Select(row => row.GetProperty("email").GetString()).Order());
        Assert.False(roster.GetProperty("hasNext").GetBoolean());
        using var invalidPage = await owner.GetAsync($"/api/admin/classes/{id}/enrollments?page=-1");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        var classes = await owner.GetFromJsonAsync<JsonElement>("/api/admin/classes");
        Assert.Equal(2, classes.EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == id).GetProperty("enrolled").GetInt32());
        using var learner = Client();
        await Login(learner, student);
        await Initial(owner, clock.Now.AddMinutes(-1));
        using var grant = await Post(owner, "/api/admin/learning/access/manual", new {
            requestId = Guid.NewGuid(), email = student.Email, reason = "Fixture turma"
        });
        Assert.Equal(HttpStatusCode.OK, grant.StatusCode);
        var mine = await learner.GetFromJsonAsync<JsonElement>("/api/student/classes");
        Assert.Contains(mine.EnumerateArray(), row => row.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task MeetingHidesUrlInCatalogAndAwardsOneClickAcrossReactivation()
    {
        using var owner = Client();
        using var learner = Client();
        await Login(owner, admin);
        await Login(learner, student);
        await Initial(owner, clock.Now.AddMinutes(-1));
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/learning/access/manual",
            new { requestId = Guid.NewGuid(), email = student.Email, reason = "FICTICIO teste de reunião" })).StatusCode);
        var input = new
        {
            id = (Guid?)null, title = "FICTICIO reunião", description = "FICTICIO", joinUrl = "https://meet.google.com/ficticio",
            startsAt = clock.Now, opensAt = clock.Now.AddMinutes(-1), closesAt = clock.Now.AddMinutes(1),
            published = true, cancelled = false, mediation = false
        };
        var created = await Post(owner, "/api/admin/events/meetings", input);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        createdMeetings.Add(id);
        var route = $"/api/student/events/meetings/{id}/join";
        var listed = await learner.GetStringAsync("/api/student/events");
        Assert.DoesNotContain(input.joinUrl, listed);
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, route, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/events/meetings", input with { id = id, cancelled = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, route, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/events/meetings", input with { id = id })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, route, new { })).StatusCode);
        var points = await learner.GetFromJsonAsync<JsonElement>("/api/pontos/meus");
        Assert.Equal(20, points.GetProperty("balance").GetInt64());
    }

    private async Task<Guid> AddModule(HttpClient adminClient, int level, bool published)
    {
        var response = await Post(adminClient, "/api/admin/catalog/modules",
            new { level, title = "FICTICIO módulo", description = "", position = 0, published });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var id = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        createdModules.Add(id);
        return id;
    }

    [Fact]
    public async Task PaymentReversalIsIdempotentAndPreservesIndependentAccess()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var order = new PurchaseOrder
        {
            Id = Guid.NewGuid(), BuyerEmail = student.Email!.ToUpperInvariant(), Provider = "ficticio",
            ProviderOrderRef = Guid.NewGuid().ToString("N"), Kind = "initial", Status = "pending",
            AmountCents = 10000, CreatedAt = clock.Now
        };
        createdPurchases.Add(order.Id);
        db.Add(order);
        await db.SaveChangesAsync();
        string Key() => Guid.NewGuid().ToString("N");
        var confirmation = new PurchasePayments.VerifiedEvent(order.Provider, order.ProviderOrderRef, Key(), "confirmed", order.AmountCents);
        Assert.Equal("amount_mismatch", await PurchasePayments.RecordVerifiedEvent(db, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(), confirmation with { AmountCents = 1 }, clock.Now, default));
        Assert.Equal("confirmed", await PurchasePayments.RecordVerifiedEvent(db, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(), confirmation, clock.Now, default));
        Assert.Equal("duplicate", await PurchasePayments.RecordVerifiedEvent(db, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(), confirmation, clock.Now, default));
        var paid = new LearningGrant { Id = Guid.NewGuid(), StudentId = student.Id, GrantedBy = admin.Id, PurchaseOrderId = order.Id,
            Reason = "FICTICIO ativação", StartsAt = clock.Now, EndsAt = clock.Now.AddYears(2) };
        db.Add(paid);
        db.Add(new LearningGrant { Id = Guid.NewGuid(), StudentId = student.Id, GrantedBy = admin.Id,
            Reason = "FICTICIO independente", StartsAt = clock.Now, EndsAt = clock.Now.AddYears(2) });
        await db.SaveChangesAsync();
        var reverse = confirmation with { EventRef = Key(), Kind = "chargeback" };
        Assert.Equal("chargeback", await PurchasePayments.RecordVerifiedEvent(db, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(), reverse, clock.Now, default));
        Assert.Equal("duplicate", await PurchasePayments.RecordVerifiedEvent(db, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(), reverse, clock.Now, default));
        Assert.Equal("chargeback", await PurchasePayments.RecordVerifiedEvent(db, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(), confirmation with { EventRef = Key() }, clock.Now, default));
        Assert.NotNull(await db.Set<LearningGrant>().AsNoTracking().Where(row => row.Id == paid.Id).Select(row => row.RevokedAt).SingleAsync());
        Assert.Null(await db.Set<LearningGrant>().AsNoTracking()
            .Where(row => row.StudentId == student.Id && row.PurchaseOrderId == null).Select(row => row.RevokedAt).SingleAsync());
        Assert.Equal(3, await db.Set<PaymentEvent>().CountAsync(row => row.OrderId == order.Id));
    }

    [Fact]
    public async Task GatePreservesAccountHelpAndAuthorizationWithoutExternalForms()
    {
        using var client = Client(); using var owner = Client(); await Login(client, student); await Login(owner, admin);
        foreach (var route in new[] { "/api/student/help", "/api/student/access", "/api/auth/session", "/api/student/entry" }) Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/pontos/meus")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/session")).StatusCode);
        var entry = await client.GetFromJsonAsync<JsonElement>("/api/student/entry");
        Assert.Equal("initial_not_configured", entry.GetProperty("status").GetString()); Assert.Equal(JsonValueKind.Null, entry.GetProperty("nativeInitial").ValueKind);
        Assert.Equal(new[] { "initialCompleted", "nativeInitial", "status" }, entry.EnumerateObject().Select(x => x.Name).Order().ToArray());
        await Initial(owner, clock.Now.AddMinutes(-1));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/pontos/meus")).StatusCode);
    }

    private sealed class Factory(string connection, string directory, TestClock clock) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test"); builder.UseSetting("ConnectionStrings:Database", connection); builder.UseSetting("Auth:KeysPath", Path.Combine(directory, "auth-keys"));
            builder.UseSetting("NativeForms:AllowSyntheticPublication", "true");
            builder.UseSetting("Learning:PrivateMaterialsPath", Path.Combine(directory, "materials"));
            builder.UseSetting("Learning:MaterialUploadLimitBytes", "4096");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(clock);
            });
        }
    }
    private sealed class TestClock : TimeProvider { public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow() => Now; }
}

public sealed class EntryCalendarTests
{
    [Theory]
    [InlineData("2018-10-15T15:00:00Z", "2018-11-14T14:00:00Z", 719)]
    [InlineData("2019-01-20T14:00:00Z", "2019-02-19T15:00:00Z", 721)]
    [InlineData("2026-11-05T15:42:00Z", "2026-12-05T15:42:00Z", 720)]
    public void ThirtyLocalCalendarDaysPreserveHourAcrossHistoricalOffsets(string initial, string expected, int hours)
    {
        var start = DateTimeOffset.Parse(initial, CultureInfo.InvariantCulture); var result = EntryPolicy.FollowUpAvailableAt(start);
        Assert.Equal(DateTimeOffset.Parse(expected, CultureInfo.InvariantCulture), result); Assert.Equal(hours, (result!.Value - start).TotalHours);
    }
    [Theory]
    [InlineData("2018-10-05T03:30:00Z")]
    [InlineData("2019-01-18T01:30:00Z")]
    public void InvalidOrAmbiguousHistoricalLocalTargetRequiresExplicitResolution(string initial) => Assert.Null(EntryPolicy.FollowUpAvailableAt(DateTimeOffset.Parse(initial, CultureInfo.InvariantCulture)));
}
