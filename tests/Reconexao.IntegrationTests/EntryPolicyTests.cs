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
    private readonly string googleEmail = "ficticio-entry-" + Guid.NewGuid().ToString("N") + "@gmail.com";
    private readonly FakeGoogle google = new();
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
        factory = new Factory(connection, directory, google, clock);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); await db.Database.MigrateAsync();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        student = await Create("aluno"); other = await Create("aluno"); admin = await Create("admin");
        db.Add(new GoogleIdentityLink { UserId = student.Id, Issuer = GoogleIntegration.Issuer, Subject = "FICTICIO_ENTRY_SUB_" + student.Id, Email = googleEmail, LinkedAt = DateTimeOffset.Parse("2000-01-01T00:00:00Z", CultureInfo.InvariantCulture) });
        var vault = scope.ServiceProvider.GetRequiredService<GoogleVault>();
        db.Add(new GoogleOwnerAuthorization { Id = 1, Subject = "FICTICIO_OWNER", ProtectedTokens = vault.Protect(JsonSerializer.Serialize(new GoogleTokens("FICTICIO_ACCESS", "FICTICIO_REFRESH", DateTimeOffset.UtcNow.AddHours(1), "FICTICIO_OWNER", "ficticio-owner@gmail.com")), "owner-tokens"), Status = "authorized", AuthorizedBy = admin.Id, AuthorizedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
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
            var forms = await db.Set<GoogleFormRegistration>().Where(x => x.RegisteredBy == admin.Id).Select(x => x.Id).ToListAsync();
            await EntryTestFixtures.RemoveOwned(db, users, forms);
            await db.Set<CourseLesson>().Where(row => createdModules.Contains(row.ModuleId)).ExecuteDeleteAsync();
            await db.Set<CourseMaterial>().Where(row => createdModules.Contains(row.ModuleId)).ExecuteDeleteAsync();
            await db.Set<CourseModule>().Where(row => createdModules.Contains(row.Id)).ExecuteDeleteAsync();
            await db.Set<LearningGrant>().Where(row => users.Contains(row.StudentId) && row.GrantedBy == admin.Id).ExecuteDeleteAsync();
            await db.Set<PaymentEvent>().Where(row => createdPurchases.Contains(row.OrderId)).ExecuteDeleteAsync();
            await db.Set<PurchaseOrder>().Where(row => createdPurchases.Contains(row.Id)).ExecuteDeleteAsync();
            await db.Set<GoogleIdentityLink>().Where(x => users.Contains(x.UserId)).ExecuteDeleteAsync();
            await db.Set<GoogleOwnerAuthorization>().Where(x => x.AuthorizedBy == admin.Id).ExecuteDeleteAsync();
            await db.Set<GoogleAttempt>().Where(x => users.Contains(x.UserId)).ExecuteDeleteAsync();
            await db.Set<GoogleAuditEvent>().Where(x => x.ActorId != null && users.Contains(x.ActorId)).ExecuteDeleteAsync();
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
    private async Task<(Guid Id, string Activity, string Form)> Register(HttpClient client, string kind, string? activity = null, int version = 1, DateOnly? day = null, Guid? moduleId = null, Guid? lessonId = null)
    {
        var formId = "FICTICIO_" + Guid.NewGuid().ToString("N"); activity ??= "activity-" + Guid.NewGuid().ToString("N"); google.Add(formId);
        var result = await Post(client, "/api/admin/google/forms/catalog", new { formId, activityId = activity, version, kind, dayDate = day, moduleId, lessonId, operatorConfirmed = true });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode); var id = (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid(); return (id, activity, formId);
    }
    private async Task Backdate(Guid id, DateTimeOffset instant)
    {
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var row = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id);
        row.RegisteredAt = instant; await db.SaveChangesAsync();
    }
    private async Task Sync(HttpClient owner, Guid id)
    {
        var result = await (await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal("synced", result.GetProperty("status").GetString());
    }
    private async Task<(Guid Id, string Activity, string Form)> Initial(HttpClient owner, DateTimeOffset instant)
    {
        var initial = await Register(owner, "initial"); await Backdate(initial.Id, instant.AddDays(-1));
        google.Forms[initial.Form].Responses = [Response("initial-response", googleEmail, instant)]; await Sync(owner, initial.Id); return initial;
    }
    private static JsonElement Response(string id, string email, DateTimeOffset instant, bool complete = true, string value = "FICTICIO") => JsonSerializer.SerializeToElement(new
    {
        responseId = id, respondentEmail = email, createTime = instant.UtcDateTime.ToString("O"), lastSubmittedTime = instant.UtcDateTime.ToString("O"),
        answers = Enumerable.Range(1, complete ? 5 : 4).ToDictionary(i => "q" + i, _ => new { textAnswers = new { answers = new[] { new { value } } } })
    });
    private async Task<List<GoogleActivityCompletion>> Facts()
    {
        using var scope = factory.Services.CreateScope(); return await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<GoogleActivityCompletion>().AsNoTracking().Where(x => x.UserId == student.Id).ToListAsync();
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
    public async Task GatePreservesExactAccountTechnicalHelpRoutesAndAuthorizationBeforeInitial()
    {
        using var anonymous = Client(); using var client = Client(); using var owner = Client(); await Login(client, student); await Login(owner, admin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/student/entry")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Post(anonymous, "/api/relatos", new { text = "FICTICIO" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/student/entry")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(owner, "/api/relatos", new { text = "FICTICIO" })).StatusCode);
        var denied = await Post(client, "/api/relatos", new { text = "FICTICIO" }); Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal("initial_required", (await denied.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        var adminRoute = await client.GetAsync("/api/admin/relatos"); Assert.Equal(HttpStatusCode.Forbidden, adminRoute.StatusCode); Assert.DoesNotContain("initial_required", await adminRoute.Content.ReadAsStringAsync());
        foreach (var route in new[] { "/api/auth/session", "/api/auth/csrf", "/api/google/link", "/api/student/help", "/api/student/access", "/health/live", "/health/ready", "/api/foundation" }) Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(route)).StatusCode);
        var summary = await client.GetFromJsonAsync<JsonElement>("/api/student/entry"); Assert.Equal("initial_not_configured", summary.GetProperty("status").GetString()); Assert.False(summary.GetProperty("initialCompleted").GetBoolean()); Assert.Equal(JsonValueKind.Null, summary.GetProperty("initial").ValueKind);
        Assert.NotEqual(HttpStatusCode.OK, (await client.GetAsync("/api/auth/login")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/google/link/callback?state=FICTICIO")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Post(client, "/api/auth/logout", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/student/entry")).StatusCode);
    }

    [Fact]
    public async Task DisabledGoogleCannotBypassGateOrLaunchAndProofDoesNotCompleteInitial()
    {
        using var owner = Client(); using var client = Client(); await Login(owner, admin); await Login(client, student);
        var proof = await Register(owner, "proof"); google.Forms[proof.Form].Responses = [Response("proof", googleEmail, DateTimeOffset.UtcNow.AddSeconds(1))]; await Sync(owner, proof.Id);
        Assert.Empty(await Facts()); Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/student/forms/{proof.Id}/open")).StatusCode);
        var initial = await Register(owner, "initial");
        await using var disabled = factory.WithWebHostBuilder(builder => builder.UseSetting("Google:Enabled", "false")); using var disabledClient = Client(disabled); await Login(disabledClient, student);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(disabledClient, "/api/relatos", new { text = "FICTICIO" })).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Post(disabledClient, "/api/google/link/start", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await disabledClient.GetAsync($"/api/student/forms/{initial.Id}/open")).StatusCode);
        var summary = await disabledClient.GetFromJsonAsync<JsonElement>("/api/student/entry"); Assert.False(summary.GetProperty("initial").GetProperty("available").GetBoolean()); Assert.Equal(JsonValueKind.Null, summary.GetProperty("initial").GetProperty("formUrl").ValueKind);
    }

    [Fact]
    public async Task InitialCompletionIsImmutableAcrossEditsExtraResponsesVersionsAndQuarantine()
    {
        using var owner = Client(); using var client = Client(); await Login(owner, admin); await Login(client, student); var initial = await Register(owner, "initial");
        var instant = DateTimeOffset.UtcNow.AddSeconds(1); google.Forms[initial.Form].Responses = [Response("incomplete", googleEmail, instant, false)]; await Sync(owner, initial.Id); Assert.Empty(await Facts());
        google.Forms[initial.Form].Responses = [Response("accepted", googleEmail, instant)]; await Sync(owner, initial.Id);
        var original = Assert.Single(await Facts()); Assert.Equal("initial", original.Kind); Assert.Equal(initial.Id, original.RegistrationId);
        Assert.Equal(HttpStatusCode.Created, (await Post(client, "/api/relatos", new { text = "FICTICIO apos inicial" })).StatusCode);
        google.Forms[initial.Form].Responses = [Response("accepted", googleEmail, instant, true, "EDITADO_FICTICIO"), Response("extra", googleEmail, instant.AddSeconds(1))]; await Sync(owner, initial.Id);
        var v2 = await Register(owner, "initial", initial.Activity, 2); google.Forms[v2.Form].Responses = [Response("v2", googleEmail, DateTimeOffset.UtcNow.AddSeconds(1))]; await Sync(owner, v2.Id);
        var preserved = Assert.Single(await Facts()); Assert.Equal(original.Id, preserved.Id); Assert.Equal(original.RevisionId, preserved.RevisionId); Assert.Equal(original.SubmittedAt, preserved.SubmittedAt); Assert.Equal(original.RegistrationId, preserved.RegistrationId);
        var summary = await client.GetFromJsonAsync<JsonElement>("/api/student/entry"); Assert.True(summary.GetProperty("initialCompleted").GetBoolean()); Assert.Equal(2, summary.GetProperty("initial").GetProperty("version").GetInt32()); Assert.False(summary.GetProperty("initial").GetProperty("available").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/student/forms/{v2.Id}/open")).StatusCode);
        google.Forms[v2.Form].Verified = false; var sync = await (await Post(owner, $"/api/admin/google/forms/catalog/{v2.Id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>(); Assert.Equal("quarantined", sync.GetProperty("status").GetString());
        Assert.Equal(original.Id, Assert.Single(await Facts()).Id); Assert.Equal(HttpStatusCode.Created, (await Post(client, "/api/relatos", new { text = "FICTICIO preservado" })).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var originalRevision = await db.Set<GoogleResponseRevision>().SingleAsync(x => x.Id == original.RevisionId); Assert.DoesNotContain("EDITADO_FICTICIO", scope.ServiceProvider.GetRequiredService<GoogleVault>().Unprotect(originalRevision.ProtectedResponse, "form-response"));
    }

    [Fact]
    public async Task FollowUpUsesCalendarBoundarySubmissionTimestampAndIndependentRegisteredActivities()
    {
        using var owner = Client(); using var client = Client(); await Login(owner, admin); await Login(client, student);
        var submitted = DateTimeOffset.UtcNow.AddDays(-31); await Initial(owner, submitted); var due = EntryPolicy.FollowUpAvailableAt(Assert.Single(await Facts()).SubmittedAt)!.Value;
        var follow = await Register(owner, "followup"); await Backdate(follow.Id, submitted.AddDays(-1)); clock.Now = due.AddTicks(-1);
        var before = await client.GetFromJsonAsync<JsonElement>("/api/student/entry"); var first = before.GetProperty("followUps")[0]; Assert.False(first.GetProperty("available").GetBoolean()); Assert.Equal(JsonValueKind.Null, first.GetProperty("formUrl").ValueKind); Assert.Equal(due, first.GetProperty("availableAt").GetDateTimeOffset());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/student/forms/{follow.Id}/open")).StatusCode);
        clock.Now = due; var ready = await client.GetFromJsonAsync<JsonElement>("/api/student/entry"); Assert.True(ready.GetProperty("followUps")[0].GetProperty("available").GetBoolean());
        var open = await client.GetFromJsonAsync<JsonElement>($"/api/student/forms/{follow.Id}/open"); Assert.Equal("https://docs.google.com/forms/d/e/" + follow.Form + "/viewform", open.GetProperty("formUrl").GetString());
        google.Forms[follow.Form].Responses = [Response("too-early", googleEmail, due.AddMilliseconds(-1))]; await Sync(owner, follow.Id); Assert.Single(await Facts());
        google.Forms[follow.Form].Responses = [Response("too-early", googleEmail, due.AddMilliseconds(-1)), Response("at-boundary", googleEmail, due)]; await Sync(owner, follow.Id); await Sync(owner, follow.Id);
        var facts = await Facts(); Assert.Equal(2, facts.Count); var accepted = facts.Single(x => x.Kind == "followup"); Assert.Equal(due, accepted.SubmittedAt);
        var another = await Register(owner, "followup"); var summary = await client.GetFromJsonAsync<JsonElement>("/api/student/entry"); Assert.Equal(2, summary.GetProperty("followUps").GetArrayLength());
        var completed = summary.GetProperty("followUps").EnumerateArray().Single(x => x.GetProperty("registrationId").GetGuid() == follow.Id); Assert.True(completed.GetProperty("completed").GetBoolean()); Assert.False(completed.GetProperty("available").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/student/forms/{follow.Id}/open")).StatusCode); Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/student/forms/{another.Id}/open")).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var early = await db.Set<GoogleImportedResponse>().SingleAsync(x => x.RegistrationId == follow.Id && x.ResponseId == "too-early"); Assert.Equal("followup_not_available", early.State); Assert.Equal(student.Id, early.AssociatedUserId);
    }

    [Fact]
    public async Task CommonAndDayDirectRepliesBeforeInitialStayPendingWithoutRetroactiveConclusion()
    {
        using var owner = Client(); using var client = Client(); await Login(owner, admin); await Login(client, student);
        var submitted = DateTimeOffset.UtcNow.AddHours(-1); var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var common = await Register(owner, "common"); var day = await Register(owner, "day", day: DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(submitted, zone).DateTime));
        foreach (var registration in new[] { common, day })
        {
            await Backdate(registration.Id, submitted.AddDays(-1)); google.Forms[registration.Form].Responses = [Response("before-initial", googleEmail, submitted)]; await Sync(owner, registration.Id);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/student/forms/{registration.Id}/open")).StatusCode);
        }
        Assert.Empty(await Facts()); await Initial(owner, submitted.AddHours(-1));
        foreach (var registration in new[] { common, day }) await Sync(owner, registration.Id);
        Assert.Single(await Facts());
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var pending = await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == common.Id || x.RegistrationId == day.Id).ToListAsync(); Assert.All(pending, x => { Assert.Equal("before_initial", x.State); Assert.Equal(student.Id, x.AssociatedUserId); });
    }

    [Theory]
    [InlineData("common")]
    [InlineData("day")]
    public async Task A2Reproduction_LaterSubmissionImportedBeforeInitialRemainsPending(string kind)
    {
        using var owner = Client(); await Login(owner, admin);
        var initialAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(-2).AddHours(13), TimeSpan.Zero);
        var laterAt = initialAt.AddMinutes(3);
        var initial = await Register(owner, "initial");
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var later = await Register(owner, kind, day: kind == "day" ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(laterAt, zone).DateTime) : null);
        await Backdate(initial.Id, initialAt.AddDays(-1)); await Backdate(later.Id, initialAt.AddDays(-1));
        google.Forms[initial.Form].Responses = [Response("a2-initial", googleEmail, initialAt)];
        google.Forms[later.Form].Responses = [Response("a2-later", googleEmail, laterAt)];

        await Sync(owner, later.Id); Assert.Empty(await Facts());
        GoogleImportedResponse before;
        GoogleResponseRevision original;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            before = await db.Set<GoogleImportedResponse>().AsNoTracking().SingleAsync(x => x.RegistrationId == later.Id);
            original = await db.Set<GoogleResponseRevision>().AsNoTracking().SingleAsync(x => x.ResponseId == before.Id);
            Assert.Equal("before_initial", before.State); Assert.Equal(student.Id, before.AssociatedUserId);
            Assert.Equal(laterAt, before.SubmittedAt);
        }

        await Sync(owner, initial.Id);
        var initialFact = Assert.Single(await Facts()); Assert.Equal(initialAt, initialFact.SubmittedAt);
        Assert.True(original.SubmittedAt > initialFact.SubmittedAt);
        await Sync(owner, later.Id); await Sync(owner, later.Id);
        Assert.Single(await Facts());
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var pending = await db.Set<GoogleImportedResponse>().AsNoTracking().SingleAsync(x => x.Id == before.Id);
            // Characterization of A2 only; reassociation and historical repair are not approved.
            Assert.Equal("before_initial", pending.State); Assert.Equal(student.Id, pending.AssociatedUserId);
            Assert.Equal(before.ContentHash, pending.ContentHash); Assert.Equal(before.ProtectedResponse, pending.ProtectedResponse);
            var revision = await db.Set<GoogleResponseRevision>().AsNoTracking().SingleAsync(x => x.ResponseId == before.Id);
            Assert.Equal(original.Id, revision.Id); Assert.Equal(original.ContentHash, revision.ContentHash);
        }

        if (kind == "common")
        {
            google.Forms[later.Form].Responses = [Response("without-access", googleEmail, laterAt.AddSeconds(30))];
            await Sync(owner, later.Id);
            Assert.Single(await Facts());
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var withheld = await db.Set<GoogleImportedResponse>().SingleAsync(row =>
                row.RegistrationId == later.Id && row.ResponseId == "without-access");
            Assert.Equal("access_required", withheld.State);
            db.Add(new LearningGrant { Id = Guid.NewGuid(), GrantedBy = admin.Id, StudentId = student.Id,
                Reason = "Fixture de vigência anterior à sincronização", StartsAt = laterAt.AddMinutes(1),
                EndsAt = laterAt.AddMinutes(2) });
            await db.SaveChangesAsync();
        }
        google.Forms[later.Form].Responses = [Response("a2-later", googleEmail, laterAt), Response("a2-ordered-control", googleEmail, laterAt.AddMinutes(1))];
        await Sync(owner, later.Id);
        var facts = await Facts(); Assert.Equal(2, facts.Count);
        Assert.Equal(laterAt.AddMinutes(1), facts.Single(x => x.Kind == kind).SubmittedAt);
    }

    [Fact]
    public async Task UnlinkedAndBeforeLinkResponsesNeverReassociateAndOldAssociatedRowsDoNotBackfill()
    {
        using var owner = Client(); await Login(owner, admin); var initial = await Register(owner, "initial");
        var submitted = DateTimeOffset.UtcNow.AddSeconds(1); var otherEmail = "ficticio-other-" + Guid.NewGuid().ToString("N") + "@gmail.com";
        google.Forms[initial.Form].Responses = [Response("unlinked", otherEmail, submitted)]; await Sync(owner, initial.Id);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); db.Add(new GoogleIdentityLink { UserId = other.Id, Issuer = GoogleIntegration.Issuer, Subject = "FICTICIO_OTHER", Email = otherEmail, LinkedAt = submitted.AddSeconds(-1) });
            var a = await db.Set<GoogleIdentityLink>().SingleAsync(x => x.UserId == student.Id); a.LinkedAt = submitted.AddSeconds(1); await db.SaveChangesAsync();
        }
        google.Forms[initial.Form].Responses = [Response("unlinked", otherEmail, submitted), Response("before-link", googleEmail, submitted)]; await Sync(owner, initial.Id);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var a = await db.Set<GoogleIdentityLink>().SingleAsync(x => x.UserId == student.Id); a.LinkedAt = submitted.AddDays(-1); await db.SaveChangesAsync();
            var payload = Response("historical-associated", googleEmail, submitted); var vault = scope.ServiceProvider.GetRequiredService<GoogleVault>();
            var row = new GoogleImportedResponse { RegistrationId = initial.Id, ResponseId = "historical-associated", ContentHash = GoogleFormsImporter.ResponseHash(payload), ProtectedResponse = vault.Protect(payload.GetRawText(), "form-response"), State = "associated", AssociatedUserId = student.Id, CreatedAt = submitted, SubmittedAt = submitted, ReceivedAt = DateTimeOffset.UtcNow, ProcessedAt = DateTimeOffset.UtcNow }; db.Add(row); await db.SaveChangesAsync();
            db.Add(new GoogleResponseRevision { ResponseId = row.Id, ContentHash = row.ContentHash, ProtectedResponse = row.ProtectedResponse, SubmittedAt = submitted, ObservedAt = DateTimeOffset.UtcNow }); await db.SaveChangesAsync();
        }
        google.Forms[initial.Form].Responses = [Response("unlinked", otherEmail, submitted), Response("before-link", googleEmail, submitted), Response("historical-associated", googleEmail, submitted)]; await Sync(owner, initial.Id);
        Assert.Empty(await Facts());
        using var check = factory.Services.CreateScope(); var dbCheck = check.ServiceProvider.GetRequiredService<FoundationDbContext>(); var rows = await dbCheck.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == initial.Id).ToListAsync();
        Assert.Equal("unlinked", rows.Single(x => x.ResponseId == "unlinked").State); Assert.Null(rows.Single(x => x.ResponseId == "unlinked").AssociatedUserId); Assert.Equal("before_link", rows.Single(x => x.ResponseId == "before-link").State); Assert.Null(rows.Single(x => x.ResponseId == "before-link").AssociatedUserId);
        Assert.Empty(await dbCheck.Set<GoogleActivityCompletion>().Where(x => x.UserId == other.Id).ToListAsync());
    }

    [Fact]
    public async Task CatalogKeepsOneInitialActivityStableKindsAndConcurrentCompletionsUnique()
    {
        using var owner = Client(); await Login(owner, admin); var v1 = await Register(owner, "initial");
        var secondForm = "FICTICIO_" + Guid.NewGuid().ToString("N"); google.Add(secondForm);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, "/api/admin/google/forms/catalog", new { formId = secondForm, activityId = "different-initial", version = 1, kind = "initial", operatorConfirmed = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, "/api/admin/google/forms/catalog", new { formId = secondForm, activityId = v1.Activity, version = 2, kind = "common", operatorConfirmed = true })).StatusCode);
        var v2 = await Register(owner, "initial", v1.Activity, 2); var submitted = DateTimeOffset.UtcNow.AddHours(-1);
        await Backdate(v1.Id, submitted.AddDays(-1)); await Backdate(v2.Id, submitted.AddDays(-1));
        google.Forms[v1.Form].Responses = [Response("concurrent-a", googleEmail, submitted)]; google.Forms[v2.Form].Responses = [Response("concurrent-b", googleEmail, submitted.AddSeconds(1))];
        await Task.WhenAll(Sync(owner, v1.Id), Sync(owner, v2.Id)); var fact = Assert.Single(await Facts());
        await Sync(owner, v1.Id); await Sync(owner, v2.Id); Assert.Equal(fact.Id, Assert.Single(await Facts()).Id);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); Assert.Equal(2, await db.Set<GoogleImportedResponse>().CountAsync(x => x.RegistrationId == v1.Id || x.RegistrationId == v2.Id));
        Assert.Equal(10, (await db.Set<PointAward>().SingleAsync(x => x.UserId == student.Id)).Points);
        using var anonymous = Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/pontos/meus")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/pontos/meus")).StatusCode);
        using var learner = Client();
        await Login(learner, student);
        var points = await learner.GetFromJsonAsync<JsonElement>("/api/pontos/meus?userId=" + admin.Id);
        Assert.Equal(10, points.GetProperty("balance").GetInt64());
        Assert.Equal(200, points.GetProperty("target").GetInt32());
        Assert.Equal(10, Assert.Single(points.GetProperty("recent").EnumerateArray()).GetProperty("points").GetInt32());
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/admin/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync("/api/admin/dashboard")).StatusCode);
        var dashboard = await owner.GetFromJsonAsync<JsonElement>("/api/admin/dashboard");
        Assert.InRange(dashboard.GetProperty("initialCompleted").GetInt32(), 1, dashboard.GetProperty("students").GetInt32());
    }

    [Fact]
    public async Task DayIsListedInBrasiliaAndTwoFormsOnSameDateAwardOnlyOnce()
    {
        using var owner = Client();
        using var learner = Client();
        await Login(owner, admin);
        await Login(learner, student);
        // A submissão às 23:59:59 de Brasília deve estar no passado mesmo antes das 03h UTC.
        var initialAt = new DateTimeOffset(DateTime.UtcNow.Date.AddDays(-3).AddHours(18), TimeSpan.Zero);
        await Initial(owner, initialAt);
        var midnight = initialAt.AddDays(1).Date.AddHours(3);
        var dayEnds = new DateTimeOffset(midnight.AddDays(1), TimeSpan.Zero);
        var submitted = dayEnds.AddSeconds(-1);
        var day = DateOnly.FromDateTime(midnight);
        var first = await Register(owner, "day", day: day);
        var second = await Register(owner, "day", day: day);
        await Backdate(first.Id, initialAt);
        await Backdate(second.Id, initialAt);
        clock.Now = submitted;
        var entry = await learner.GetFromJsonAsync<JsonElement>("/api/student/entry");
        Assert.Equal(2, entry.GetProperty("day").GetProperty("forms").GetArrayLength());

        google.Forms[first.Form].Responses = [Response("day-first", googleEmail, submitted)];
        google.Forms[second.Form].Responses = [Response("day-second", googleEmail, submitted)];
        clock.Now = dayEnds;
        await Task.WhenAll(Sync(owner, first.Id), Sync(owner, second.Id));
        entry = await learner.GetFromJsonAsync<JsonElement>("/api/student/entry");
        Assert.Equal(JsonValueKind.Null, entry.GetProperty("day").ValueKind);
        Assert.Equal(3, (await Facts()).Count);
        var points = await learner.GetFromJsonAsync<JsonElement>("/api/pontos/meus");
        Assert.Equal(20, points.GetProperty("balance").GetInt64());
    }

    [Fact]
    public async Task InitialSnapshotChangeAfterResponseRollsBackCompletionRevisionAndImportedRow()
    {
        using var owner = Client(); using var client = Client(); await Login(owner, admin); await Login(client, student); var initial = await Register(owner, "initial");
        google.Forms[initial.Form].Responses = [Response("rollback-initial", googleEmail, DateTimeOffset.UtcNow.AddSeconds(1))];
        google.Forms[initial.Form].SnapshotReads = 0; google.Forms[initial.Form].ChangeOnSnapshotRead = 2;
        var result = await (await Post(owner, $"/api/admin/google/forms/catalog/{initial.Id}/sync", new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("configuration_changed_during_scan", result.GetProperty("status").GetString()); Assert.Equal(2, google.Forms[initial.Form].SnapshotReads);
        Assert.Empty(await Facts()); Assert.Equal(HttpStatusCode.Forbidden, (await Post(client, "/api/relatos", new { text = "FICTICIO ainda bloqueado" })).StatusCode);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        Assert.Empty(await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == initial.Id).ToListAsync());
        Assert.False(await db.Set<GoogleResponseRevision>().AnyAsync(x => x.Response.RegistrationId == initial.Id));
        Assert.False(await db.Set<PointAward>().AnyAsync(x => x.UserId == student.Id));
        var registration = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == initial.Id);
        Assert.Equal("quarantined", registration.Status); Assert.Null(registration.Watermark); Assert.Null(registration.LastSyncAt);
    }

    private sealed class Factory(string connection, string directory, FakeGoogle google, TestClock clock) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test"); builder.UseSetting("ConnectionStrings:Database", connection); builder.UseSetting("Auth:KeysPath", Path.Combine(directory, "auth-keys")); builder.UseSetting("Google:Enabled", "true");
            builder.UseSetting("Learning:PrivateMaterialsPath", Path.Combine(directory, "materials"));
            builder.UseSetting("Learning:MaterialUploadLimitBytes", "4096");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IGoogleTransport>(); services.AddSingleton<IGoogleTransport>(google); services.RemoveAll<GoogleVault>(); services.AddSingleton(new GoogleVault(new EphemeralDataProtectionProvider()));
                services.RemoveAll<TimeProvider>(); services.AddSingleton<TimeProvider>(clock);
                var worker = services.Single(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(GoogleFormsWorker)); services.Remove(worker);
            });
        }
    }
    private sealed class TestClock : TimeProvider { public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow() => Now; }
    private sealed class FakeForm
    {
        public bool Verified { get; set; } = true;
        public JsonElement[] Responses { get; set; } = [];
        public int SnapshotReads { get; set; }
        public int ChangeOnSnapshotRead { get; set; }
    }
    private sealed class FakeGoogle : IGoogleTransport
    {
        public Dictionary<string, FakeForm> Forms { get; } = [];
        public void Add(string form) => Forms.Add(form, new());
        public Task<GoogleCandidate> Exchange(GoogleClient client, string code, string verifier, string nonce, string purpose, CancellationToken cancellation) => throw new InvalidOperationException("OAuth fora do escopo da fixture de entrada.");
        public Task<GoogleTokens> Refresh(GoogleClient client, GoogleTokens tokens, CancellationToken cancellation) => throw new InvalidOperationException("Refresh não previsto nesta fixture.");
        public Task Revoke(string token, CancellationToken cancellation) => throw new InvalidOperationException("Revogação não prevista nesta fixture.");
        public Task<JsonElement> Get(string path, string token, CancellationToken cancellation)
        {
            var uri = new Uri("https://forms.googleapis.com" + path); var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries); var id = segments[2]; var form = Forms[id];
            if (segments.Length > 3) return Task.FromResult(JsonSerializer.SerializeToElement(new { responses = form.Responses }));
            form.SnapshotReads++; var verified = form.Verified && (form.ChangeOnSnapshotRead == 0 || form.SnapshotReads < form.ChangeOnSnapshotRead);
            return Task.FromResult(JsonSerializer.SerializeToElement(new { formId = id, responderUri = "https://docs.google.com/forms/d/e/" + id + "/viewform?usp=FICTICIO#FICTICIO", settings = new { emailCollectionType = verified ? "VERIFIED" : "RESPONDER_INPUT" }, items = Enumerable.Range(1, 5).Select(i => new { questionItem = new { question = new { questionId = "q" + i, required = true, textQuestion = new { } } } }) }));
        }
    }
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
    [Theory]
    [InlineData("https://evil.example.test/forms/d/e/id/viewform")]
    [InlineData("http://docs.google.com/forms/d/e/id/viewform")]
    [InlineData("https://user@docs.google.com/forms/d/e/id/viewform")]
    [InlineData("https://docs.google.com/forms/d/e/id/edit")]
    public void FormLaunchRejectsUntrustedUrl(string url) => Assert.Null(EntryPolicy.FormUrl(JsonSerializer.Serialize(new { responderUri = url })));
}
