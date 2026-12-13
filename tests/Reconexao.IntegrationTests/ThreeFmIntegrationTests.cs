using System.Globalization;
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
using F = Reconexao.IntegrationTests.ThreeFmFixtures;

namespace Reconexao.IntegrationTests;

// Integração real com PostgreSQL Test; Google substituído por transporte fictício.
// Todos os formulários, configurações e respostas são SINTÉTICOS e removidos ao final.
public sealed class ThreeFmIntegrationTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "reconexao-3fm-" + Guid.NewGuid().ToString("N"));
    private readonly string password = "Ficticia-Aa1!" + Guid.NewGuid().ToString("N");
    private readonly string emailA = "ficticio-3fm-a-" + Guid.NewGuid().ToString("N") + "@gmail.com";
    private readonly string emailB = "ficticio-3fm-b-" + Guid.NewGuid().ToString("N") + "@gmail.com";
    private readonly string activity = "3fm-sintetico-" + Guid.NewGuid().ToString("N");
    private readonly FakeGoogle google = new();
    private Factory factory = null!;
    private AppUser studentA = null!, studentB = null!, studentC = null!, admin = null!;

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION") ?? throw new InvalidOperationException("Execute comando local test.");
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host != "127.0.0.1" || target.Port != 55433 || target.Database != "reconexao_test" || target.Username != "reconexao_test_app") throw new InvalidOperationException("Somente banco Test isolado.");
        factory = new Factory(connection, directory, google, true);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); await db.Database.MigrateAsync();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        studentA = await Create("aluno"); studentB = await Create("aluno"); studentC = await Create("aluno"); admin = await Create("admin");
        var vault = scope.ServiceProvider.GetRequiredService<GoogleVault>();
        var linkedAt = DateTimeOffset.UtcNow.AddDays(-2);
        db.Add(new GoogleIdentityLink { UserId = studentA.Id, Issuer = GoogleIntegration.Issuer, Subject = "FICTICIO_3FM_A_" + studentA.Id, Email = emailA, LinkedAt = linkedAt });
        db.Add(new GoogleIdentityLink { UserId = studentB.Id, Issuer = GoogleIntegration.Issuer, Subject = "FICTICIO_3FM_B_" + studentB.Id, Email = emailB, LinkedAt = linkedAt });
        db.Add(new GoogleOwnerAuthorization { Id = 1, Subject = "FICTICIO_OWNER", ProtectedTokens = vault.Protect(JsonSerializer.Serialize(new GoogleTokens("FICTICIO_ACCESS", "FICTICIO_REFRESH", DateTimeOffset.UtcNow.AddHours(1), "FICTICIO_OWNER", "ficticio-owner@gmail.com")), "owner-tokens"), Status = "authorized", AuthorizedBy = admin.Id, AuthorizedAt = DateTimeOffset.UtcNow });
        foreach (var student in new[] { studentA, studentB })
            db.Add(new LearningGrant { Id = Guid.NewGuid(), StudentId = student.Id, GrantedBy = admin.Id, Reason = "Fixture sintética 3FM", StartsAt = DateTimeOffset.UtcNow.AddDays(-3), EndsAt = DateTimeOffset.UtcNow.AddYears(1) });
        await db.SaveChangesAsync();
        var initial = "3fm-initial-" + Guid.NewGuid().ToString("N");
        foreach (var student in new[] { studentA, studentB, studentC })
            await EntryTestFixtures.InitialCompletion(db, vault, student.Id, admin.Id, initial, DateTimeOffset.UtcNow.AddDays(-1));
        async Task<AppUser> Create(string role)
        {
            var email = "3fm-" + Guid.NewGuid().ToString("N") + "@example.test"; var user = new AppUser { UserName = email, Email = email, Role = role };
            Assert.True((await manager.CreateAsync(user, password)).Succeeded); return user;
        }
    }

    public async Task DisposeAsync()
    {
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>(); var users = new[] { studentA.Id, studentB.Id, studentC.Id, admin.Id };
            var forms = await db.Set<GoogleFormRegistration>().Where(x => x.RegisteredBy == admin.Id).Select(x => x.Id).ToListAsync();
            await using (var transaction = await db.Database.BeginTransactionAsync())
            {
                await db.Database.ExecuteSqlRawAsync("SET LOCAL reconexao.threefm_test_cleanup = 'on'");
                await db.Set<ThreeFmResult>().Where(x => forms.Contains(x.RegistrationId)).ExecuteDeleteAsync();
                await db.Set<ThreeFmVersion>().Where(x => forms.Contains(x.RegistrationId)).ExecuteDeleteAsync();
                await db.Set<ThreeFmDraft>().Where(x => forms.Contains(x.RegistrationId)).ExecuteDeleteAsync();
                await transaction.CommitAsync();
            }
            await EntryTestFixtures.RemoveOwned(db, users, forms);
            await db.Set<NotificationEmail>().Where(row => row.StudentId != null && users.Contains(row.StudentId)).ExecuteDeleteAsync();
            await db.Set<LearningGrant>().Where(row => users.Contains(row.StudentId)).ExecuteDeleteAsync();
            await db.Set<GoogleIdentityLink>().Where(x => users.Contains(x.UserId)).ExecuteDeleteAsync();
            await db.Set<GoogleOwnerAuthorization>().Where(x => x.AuthorizedBy == admin.Id).ExecuteDeleteAsync();
            await db.Set<GoogleAuditEvent>().Where(x => x.ActorId != null && users.Contains(x.ActorId)).ExecuteDeleteAsync();
            await db.Users.Where(x => users.Contains(x.Id)).ExecuteDeleteAsync();
        }
        await factory.DisposeAsync();
        var full = Path.GetFullPath(directory); var temporary = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(temporary, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Temporário inválido.");
        if (Directory.Exists(full)) Directory.Delete(full, true);
    }

    private HttpClient Client(WebApplicationFactory<Program>? source = null) => (source ?? factory).CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private async Task<HttpClient> As(AppUser user, WebApplicationFactory<Program>? source = null)
    {
        var client = Client(source);
        Assert.Equal(HttpStatusCode.OK, (await Post(client, "/api/auth/login", new { email = user.Email, password })).StatusCode);
        return client;
    }
    private static async Task<HttpResponseMessage> Post(HttpClient client, string route, object body, bool csrf = true)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, route) { Content = JsonContent.Create(body) };
        if (csrf) request.Headers.Add("X-CSRF-TOKEN", (await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf")).GetProperty("token").GetString());
        return await client.SendAsync(request);
    }

    private async Task<Guid> Register(HttpClient owner, int version = 1)
    {
        var formId = "FICTICIO_3FM_" + Guid.NewGuid().ToString("N"); google.Add(formId);
        var result = await Post(owner, "/api/admin/google/forms/catalog", new { formId, activityId = activity, version, kind = "threefm", dayDate = (DateOnly?)null, operatorConfirmed = true });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        var id = (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        google.Ids[id] = formId; return id;
    }

    private static async Task<string> SaveDraft(HttpClient owner, Guid id, ThreeFmDefinition definition)
    {
        var saved = await Post(owner, $"/api/admin/3fm/forms/{id}/draft", new { definition });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        return (await saved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("hash").GetString()!;
    }

    private static async Task<Guid> Publish(HttpClient owner, Guid id, ThreeFmDefinition definition)
    {
        var hash = await SaveDraft(owner, id, definition);
        var published = await Post(owner, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = hash, confirmPublication = true });
        Assert.Equal(HttpStatusCode.Created, published.StatusCode);
        return (await published.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> Sync(HttpClient owner, Guid id)
    {
        var response = await Post(owner, $"/api/admin/google/forms/catalog/{id}/sync", new { });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<T> Db<T>(Func<FoundationDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<FoundationDbContext>());
    }

    private Task<int> Awards(AppUser user) => Db(db => db.Set<PointAward>().CountAsync(x => x.UserId == user.Id && x.Kind == ThreeFm.Kind));
    private Task<int> Results(AppUser user) => Db(db => db.Set<ThreeFmResult>().CountAsync(x => x.UserId == user.Id));
    private Task<int> Completions(AppUser user) => Db(db => db.Set<GoogleActivityCompletion>().CountAsync(x => x.UserId == user.Id && x.Kind == ThreeFm.Kind));

    [Fact]
    public async Task CompleteFlowCalculatesAwardsTenOnceAndKeepsReportPrivate()
    {
        using var owner = await As(admin); using var a = await As(studentA); using var b = await As(studentB);
        using var anonymous = Client();
        var id = await Register(owner);

        // Sem metodologia publicada: não importa, não abre e o aluno vê indisponibilidade.
        Assert.Equal("methodology_unpublished", (await Sync(owner, id)).GetProperty("status").GetString());
        Assert.Equal("unavailable", (await a.GetFromJsonAsync<JsonElement>("/api/student/3fm")).GetProperty("status").GetString());
        var closed = await a.GetAsync($"/api/student/forms/{id}/open");
        Assert.Equal(HttpStatusCode.Forbidden, closed.StatusCode);

        var hash = await SaveDraft(owner, id, F.Definition());
        var validation = await (await Post(owner, $"/api/admin/3fm/forms/{id}/draft/validate", new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(validation.GetProperty("valid").GetBoolean());
        var simulation = await Post(owner, $"/api/admin/3fm/forms/{id}/draft/simulate", new { answers = F.Answers(_ => 3) });
        Assert.Equal(HttpStatusCode.OK, simulation.StatusCode);
        Assert.Equal("75.00", (await simulation.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("calculation").GetProperty("pillars")[0].GetProperty("display").GetString());
        var published = await Post(owner, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = hash, confirmPublication = true });
        Assert.Equal(HttpStatusCode.Created, published.StatusCode);

        var pending = await a.GetFromJsonAsync<JsonElement>("/api/student/3fm");
        Assert.Equal("pending", pending.GetProperty("status").GetString());
        Assert.True(pending.GetProperty("available").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await a.GetAsync($"/api/student/forms/{id}/open")).StatusCode);

        var at = DateTimeOffset.UtcNow;
        // A: pilares 100/75/50/25 conforme vínculos sintéticos; B ainda não respondeu.
        google.Form(id).Responses = [F.Response("a-1", emailA, at, i => F.Pillar(i) switch { "fe" => 4, "forma" => 3, "forca" => 2, _ => 1 })];
        var sync = await Sync(owner, id);
        Assert.Equal(1, sync.GetProperty("imported").GetInt32());
        Assert.Equal((1, 1, 1), (await Completions(studentA), await Results(studentA), await Awards(studentA)));

        var report = await a.GetFromJsonAsync<JsonElement>("/api/student/3fm");
        Assert.Equal("completed", report.GetProperty("status").GetString());
        Assert.Equal(10, report.GetProperty("pointsAwarded").GetInt32());
        var pillars = report.GetProperty("result").GetProperty("pillars").EnumerateArray().ToArray();
        Assert.Equal(["100.00", "75.00", "50.00", "25.00"], pillars.Select(p => p.GetProperty("display").GetString()));
        Assert.Equal(["Plenitude", "Fortalecimento", "Desenvolvimento", "Reconexão"], pillars.Select(p => p.GetProperty("band").GetString()));
        Assert.Equal(["fe"], report.GetProperty("result").GetProperty("highlights").GetProperty("pillars").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(5, report.GetProperty("result").GetProperty("dimensions").GetArrayLength());
        var raw = report.GetRawText();
        Assert.DoesNotContain("numerator", raw); Assert.DoesNotContain("Frequentemente", raw); Assert.DoesNotContain(emailA, raw);
        Assert.DoesNotContain("answers", raw);

        // B não vê A; alunos e anônimos não acessam rotas administrativas.
        Assert.Equal("pending", (await b.GetFromJsonAsync<JsonElement>("/api/student/3fm")).GetProperty("status").GetString());
        var resultId = await Db(db => db.Set<ThreeFmResult>().Where(x => x.UserId == studentA.Id).Select(x => x.Id).SingleAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync($"/api/admin/3fm/results/{resultId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync("/api/admin/3fm/results")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync($"/api/admin/google/forms/catalog/{id}/responses")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(b, $"/api/admin/3fm/forms/{id}/draft", new { definition = F.Definition() })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/student/3fm")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/admin/3fm/forms")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync("/api/student/3fm")).StatusCode);

        // Admin consulta resultado com numerador/denominador preservados e integridade do snapshot.
        var detail = await owner.GetFromJsonAsync<JsonElement>($"/api/admin/3fm/results/{resultId}");
        Assert.True(detail.GetProperty("integrity").GetBoolean());
        Assert.Equal(10, detail.GetProperty("pointsAwarded").GetInt32());
        var fe = detail.GetProperty("calculation").GetProperty("pillars")[0];
        Assert.Equal(("40", "40"), (fe.GetProperty("numerator").GetString(), fe.GetProperty("denominator").GetString()));
        var list = await owner.GetFromJsonAsync<JsonElement>($"/api/admin/3fm/results?registrationId={id}");
        Assert.Single(list.GetProperty("items").EnumerateArray());

        // Reenvio, reimportação e repetição não duplicam resultado nem pontos; conclusão impede nova abertura.
        google.Form(id).Responses = [F.Response("a-1", emailA, at, i => F.Pillar(i) switch { "fe" => 4, "forma" => 3, "forca" => 2, _ => 1 }), F.Response("a-2", emailA, at.AddSeconds(5), _ => 0)];
        await Sync(owner, id); await Sync(owner, id);
        Assert.Equal((1, 1, 1), (await Completions(studentA), await Results(studentA), await Awards(studentA)));
        Assert.Equal("100.00", (await a.GetFromJsonAsync<JsonElement>("/api/student/3fm")).GetProperty("result").GetProperty("pillars")[0].GetProperty("display").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await a.GetAsync($"/api/student/forms/{id}/open")).StatusCode);
        Assert.Equal(10L, (await a.GetFromJsonAsync<JsonElement>("/api/pontos/meus")).GetProperty("balance").GetInt64());
    }

    [Fact]
    public async Task InvalidIncompleteAndIneligibleSubmissionsDoNotCompleteOrScore()
    {
        using var owner = await As(admin);
        var id = await Register(owner); await Publish(owner, id, F.Definition());
        var at = DateTimeOffset.UtcNow;
        google.Form(id).Responses =
        [
            F.Response("unknown-option", emailA, at, _ => 2, replaceFirst: "Talvez"),
            F.Response("incomplete", emailB, at, _ => 2, count: 39),
        ];
        await Sync(owner, id);
        var states = await Db(db => db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == id).ToDictionaryAsync(x => x.ResponseId, x => x.State));
        Assert.Equal("threefm_answers_invalid", states["unknown-option"]);
        Assert.Equal("incomplete", states["incomplete"]);
        Assert.Equal((0, 0, 0, 0), (await Completions(studentA), await Results(studentA), await Awards(studentA), await Results(studentB)));

        // Aluno sem direito de acesso vigente não conclui (mesma regra dos exercícios comuns).
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            db.Add(new GoogleIdentityLink { UserId = studentC.Id, Issuer = GoogleIntegration.Issuer, Subject = "FICTICIO_3FM_C_" + studentC.Id, Email = "ficticio-3fm-c-" + studentC.Id[..8] + "@gmail.com", LinkedAt = at.AddDays(-1) });
            await db.SaveChangesAsync();
        }
        var emailC = await Db(db => db.Set<GoogleIdentityLink>().Where(x => x.UserId == studentC.Id).Select(x => x.Email).SingleAsync());
        google.Form(id).Responses = [F.Response("no-access", emailC, at, _ => 4)];
        await Sync(owner, id);
        Assert.Equal("access_required", await Db(db => db.Set<GoogleImportedResponse>().Where(x => x.ResponseId == "no-access").Select(x => x.State).SingleAsync()));
        Assert.Equal(0, await Results(studentC));
        using var c = await As(studentC);
        Assert.Equal("access_required", (await c.GetFromJsonAsync<JsonElement>("/api/student/3fm")).GetProperty("reason").GetString());
    }

    [Fact]
    public async Task PublishedVersionsAndResultsAreImmutableAndNewVersionsPreserveHistory()
    {
        using var owner = await As(admin);
        var id = await Register(owner);
        var v1 = await Publish(owner, id, F.Definition());
        var at = DateTimeOffset.UtcNow;
        google.Form(id).Responses = [F.Response("a", emailA, at, i => i <= 10 ? 4 : 0)];
        await Sync(owner, id);
        var before = await Db(db => db.Set<ThreeFmResult>().AsNoTracking().SingleAsync(x => x.UserId == studentA.Id));
        Assert.Equal(v1, before.VersionId);

        // Nova versão com pesos diferentes não recalcula o resultado anterior.
        var v2 = await Publish(owner, id, F.Definition(weight: i => i <= 5 ? 3m : 1m));
        Assert.NotEqual(v1, v2);
        google.Form(id).Responses = [F.Response("a", emailA, at, i => i <= 10 ? 4 : 0), F.Response("b", emailB, at.AddSeconds(1), i => i <= 10 ? 4 : 0)];
        await Sync(owner, id);
        var after = await Db(db => db.Set<ThreeFmResult>().AsNoTracking().SingleAsync(x => x.UserId == studentA.Id));
        Assert.Equal((before.Id, before.VersionId, before.CalculationHash, before.Calculation), (after.Id, after.VersionId, after.CalculationHash, after.Calculation));
        Assert.Equal(v2, await Db(db => db.Set<ThreeFmResult>().Where(x => x.UserId == studentB.Id).Select(x => x.VersionId).SingleAsync()));

        var form = await owner.GetFromJsonAsync<JsonElement>($"/api/admin/3fm/forms/{id}");
        Assert.Equal([2, 1], form.GetProperty("versions").EnumerateArray().Select(x => x.GetProperty("number").GetInt32()));
        var original = await owner.GetFromJsonAsync<JsonElement>($"/api/admin/3fm/versions/{v1}");
        Assert.All(original.GetProperty("definition").GetProperty("questions").EnumerateArray(), q => Assert.Equal(1m, q.GetProperty("weight").GetDecimal()));

        // O banco recusa alteração ou exclusão de versões/resultados mesmo fora da API.
        foreach (var sql in new[]
        {
            $"UPDATE \"ThreeFmVersion\" SET \"Synthetic\" = false WHERE \"Id\" = '{v1}'",
            $"DELETE FROM \"ThreeFmVersion\" WHERE \"Id\" = '{v1}'",
            $"UPDATE \"ThreeFmResult\" SET \"Calculation\" = 'adulterado' WHERE \"Id\" = {before.Id}",
            $"DELETE FROM \"ThreeFmResult\" WHERE \"Id\" = {before.Id}",
        })
        {
            var error = await Assert.ThrowsAsync<PostgresException>(() => Db(db => db.Database.ExecuteSqlRawAsync(sql)));
            Assert.Equal("P3F01", error.SqlState);
        }
        Assert.Equal(1, await Awards(studentA));
    }

    [Fact]
    public async Task PublicationRequiresValidConfirmedCurrentDraftAndCsrf()
    {
        using var owner = await As(admin);
        var id = await Register(owner);
        var invalid = F.Definition() with { Questions = F.Definition().Questions.Select((q, i) => i == 0 ? q with { Weight = 0 } : q).ToArray() };
        var hash = await SaveDraft(owner, id, invalid);
        var rejected = await Post(owner, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = hash, confirmPublication = true });
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
        Assert.Contains("question_weight_invalid", await rejected.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, $"/api/admin/3fm/forms/{id}/draft/simulate", new { answers = F.Answers(_ => 1) })).StatusCode);

        hash = await SaveDraft(owner, id, F.Definition());
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(owner, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = hash, confirmPublication = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(owner, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = "0" + hash[1..], confirmPublication = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(owner, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = hash, confirmPublication = true }, csrf: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(owner, $"/api/admin/3fm/forms/{id}/draft", new { definition = F.Definition() }, csrf: false)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await Post(owner, $"/api/admin/3fm/forms/{id}/draft/simulate", new { answers = F.Answers(_ => 1, 39) })).StatusCode);
        Assert.Equal(0, await Db(db => db.Set<ThreeFmVersion>().CountAsync(x => x.RegistrationId == id)));

        // Fora do ambiente Test autorizado, configuração sintética nunca é publicada.
        await using var strict = new Factory(Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION")!, directory, google, false);
        using var strictOwner = await As(admin, strict);
        var blocked = await Post(strictOwner, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = hash, confirmPublication = true });
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains("synthetic_not_publishable", await blocked.Content.ReadAsStringAsync());
        // O login no segundo host encerra a sessão anterior (D20); entra de novo para continuar.
        using var current = await As(admin);
        Assert.Equal(HttpStatusCode.Unauthorized, (await owner.GetAsync("/api/admin/3fm/forms")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Post(current, $"/api/admin/3fm/forms/{id}/publish", new { draftHash = hash, confirmPublication = true })).StatusCode);

        // Registro: um único instrumento 3FM e somente formulários de escolha única obrigatória.
        var other = "FICTICIO_3FM_OTHER_" + Guid.NewGuid().ToString("N"); google.Add(other);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(current, "/api/admin/google/forms/catalog", new { formId = other, activityId = "outro-3fm-" + Guid.NewGuid().ToString("N"), version = 1, kind = "threefm", dayDate = (DateOnly?)null, operatorConfirmed = true })).StatusCode);
        var checkbox = "FICTICIO_3FM_CHECKBOX_" + Guid.NewGuid().ToString("N"); google.Add(checkbox, "CHECKBOX");
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(current, "/api/admin/google/forms/catalog", new { formId = checkbox, activityId = activity, version = 2, kind = "threefm", dayDate = (DateOnly?)null, operatorConfirmed = true })).StatusCode);
    }

    [Fact]
    public async Task ConcurrentImportsAndVersionChangesAwardExactlyOnce()
    {
        using var owner = await As(admin);
        var first = await Register(owner, 1); var second = await Register(owner, 2);
        await Publish(owner, first, F.Definition()); await Publish(owner, second, F.Definition());
        var at = DateTimeOffset.UtcNow;
        google.Form(first).Responses = [F.Response("v1", emailA, at, _ => 2)];
        google.Form(second).Responses = [F.Response("v2", emailA, at.AddSeconds(1), _ => 4)];
        google.Delay = TimeSpan.FromMilliseconds(150);
        var runs = await Task.WhenAll(Post(owner, $"/api/admin/google/forms/catalog/{first}/sync", new { }), Post(owner, $"/api/admin/google/forms/catalog/{second}/sync", new { }),
            Post(owner, $"/api/admin/google/forms/catalog/{first}/sync", new { }));
        google.Delay = TimeSpan.Zero;
        Assert.All(runs, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal((1, 1, 1), (await Completions(studentA), await Results(studentA), await Awards(studentA)));
        var award = await Db(db => db.Set<PointAward>().SingleAsync(x => x.UserId == studentA.Id && x.Kind == ThreeFm.Kind));
        Assert.Equal((10, activity), (award.Points, award.EventKey));
    }

    [Fact]
    public async Task FailureDuringImportRollsBackResultCompletionAndPoints()
    {
        using var owner = await As(admin);
        var id = await Register(owner); await Publish(owner, id, F.Definition());
        var at = DateTimeOffset.UtcNow;
        google.Form(id).Responses = [F.Response("a", emailA, at, _ => 3), F.Response("b", emailB, at.AddSeconds(1), _ => 3)];
        google.Form(id).FailPageTwo = true;
        Assert.Equal("provider_unavailable", (await Sync(owner, id)).GetProperty("status").GetString());
        Assert.Equal((0, 0, 0), (await Completions(studentA), await Results(studentA), await Awards(studentA)));
        Assert.Equal(0, await Db(db => db.Set<GoogleImportedResponse>().CountAsync(x => x.RegistrationId == id)));
        google.Form(id).FailPageTwo = false;
        Assert.Equal("synced", (await Sync(owner, id)).GetProperty("status").GetString());
        Assert.Equal((1, 1, 1, 1), (await Results(studentA), await Awards(studentA), await Results(studentB), await Awards(studentB)));
    }

    private sealed class Factory(string connection, string directory, FakeGoogle google, bool allowSynthetic) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test"); builder.UseSetting("ConnectionStrings:Database", connection); builder.UseSetting("Auth:KeysPath", Path.Combine(directory, "auth-keys"));
            builder.UseSetting("Google:Enabled", "true"); builder.UseSetting("ThreeFm:AllowSyntheticPublication", allowSynthetic ? "true" : "false");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IGoogleTransport>(); services.AddSingleton<IGoogleTransport>(google);
                services.RemoveAll<GoogleVault>(); services.AddSingleton(new GoogleVault(new EphemeralDataProtectionProvider()));
                var worker = services.Single(x => x.ServiceType == typeof(IHostedService) && x.ImplementationType == typeof(GoogleFormsWorker)); services.Remove(worker);
            });
        }
    }

    private sealed class FakeForm
    {
        public string Type { get; init; } = "RADIO";
        public JsonElement[] Responses { get; set; } = [];
        public bool FailPageTwo { get; set; }
    }

    private sealed class FakeGoogle : IGoogleTransport
    {
        private readonly Dictionary<string, FakeForm> forms = [];
        public Dictionary<Guid, string> Ids { get; } = [];
        public TimeSpan Delay { get; set; }
        public void Add(string formId, string type = "RADIO") { lock (forms) forms.Add(formId, new() { Type = type }); }
        public FakeForm Form(Guid registration) { lock (forms) return forms[Ids[registration]]; }
        public Task<GoogleCandidate> Exchange(GoogleClient client, string code, string verifier, string nonce, string purpose, CancellationToken cancellation) => throw new InvalidOperationException("OAuth fora do escopo.");
        public Task<GoogleTokens> Refresh(GoogleClient client, GoogleTokens tokens, CancellationToken cancellation) => Task.FromResult(tokens with { ExpiresAt = DateTimeOffset.UtcNow.AddHours(1) });
        public Task Revoke(string token, CancellationToken cancellation) => Task.CompletedTask;
        public async Task<JsonElement> Get(string path, string token, CancellationToken cancellation)
        {
            if (Delay > TimeSpan.Zero) await Task.Delay(Delay, cancellation);
            var uri = new Uri("https://forms.googleapis.com" + path); var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            FakeForm form; lock (forms) form = forms[segments[2]];
            if (segments.Length == 3) return JsonSerializer.SerializeToElement(F.Snapshot(segments[2], type: form.Type));
            var query = QueryHelpers.ParseQuery(uri.Query);
            var page = query.TryGetValue("pageToken", out var cursor) ? int.Parse(cursor!, CultureInfo.InvariantCulture) : 0;
            if (page > 0 && form.FailPageTwo) throw new GoogleIntegrationException("provider_unavailable");
            return JsonSerializer.SerializeToElement(new { responses = form.Responses.Skip(page).Take(1), nextPageToken = page + 1 < form.Responses.Length ? (page + 1).ToString(CultureInfo.InvariantCulture) : "" });
        }
    }
}
