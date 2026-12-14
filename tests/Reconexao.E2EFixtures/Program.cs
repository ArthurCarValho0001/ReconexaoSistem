using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Reconexao.Api;

const string activity = "FICTICIO_E2E_INITIAL_P03";
var versionId = Guid.Parse("d0420000-0000-4000-8000-000000000003");
try
{
    if (args.Length != 1 || args[0] is not ("prepare" or "cleanup") || Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Test") throw new InvalidOperationException();
    using var config = JsonDocument.Parse(File.ReadAllText("local-data/test.json")); var connection = config.RootElement.GetProperty("connection").GetString()!;
    var target = new NpgsqlConnectionStringBuilder(connection);
    if (target.Host != "127.0.0.1" || target.Port != 55433 || target.Database != "reconexao_test" || target.Username != "reconexao_test_app") throw new InvalidOperationException();
    await using var db = new FoundationDbContext(new DbContextOptionsBuilder<FoundationDbContext>().UseNpgsql(connection).Options);
    await using var transaction = await db.Database.BeginTransactionAsync();
    var form = await db.Set<NativeFormVersion>().SingleOrDefaultAsync(x => x.Id == versionId);
    if (form is not null && (form.ActivityId != activity || form.Kind != "initial" || form.Version != 1)) throw new InvalidOperationException();
    if (args[0] == "cleanup")
    {
        var submissions = db.Set<NativeSubmission>().Where(x => x.FormVersionId == versionId);
        var completions = db.Set<ActivityCompletion>().Where(x => x.NativeSubmissionId != null && submissions.Any(s => s.Id == x.NativeSubmissionId));
        await db.Set<PointAward>().Where(x => completions.Any(c => c.Id == x.CompletionId)).ExecuteDeleteAsync();
        await completions.ExecuteDeleteAsync(); await submissions.ExecuteDeleteAsync();
        await db.Set<NativeFormAudit>().Where(x => x.FormVersionId == versionId).ExecuteDeleteAsync();
        if (form is not null) { db.Remove(form); await db.SaveChangesAsync(); }
        if (!await db.Set<NativeFormVersion>().AnyAsync(x => x.ActivityId == activity) && !await db.Set<LegacyFormVersion>().AnyAsync(x => x.ActivityId == activity))
            await db.Set<ActivityDefinition>().Where(x => x.ActivityId == activity).ExecuteDeleteAsync();
        await transaction.CommitAsync(); Console.WriteLine("Fixture nativa E2E removida apenas do Test; Dev preservado."); return;
    }
    if (await db.Set<ActivityDefinition>().AnyAsync(x => x.Kind == "initial" && x.ActivityId != activity)) throw new InvalidOperationException();
    var admin = await db.Users.SingleAsync(x => x.Email == "admin@example.test" && x.Role == "admin");
    var student = await db.Users.SingleAsync(x => x.Email == "aluno.a@example.test" && x.Role == "aluno"); var submitted = DateTimeOffset.UtcNow.AddDays(-31);
    if (form is null)
    {
        if (!await db.Set<ActivityDefinition>().AnyAsync(x => x.ActivityId == activity)) db.Add(new ActivityDefinition { ActivityId = activity, Kind = "initial" });
        var content = new NativeContent("FICTICIO inicial E2E", "Somente Test", true, [new NativeQuestion("q1", "FICTICIO", "short", true, [])]);
        form = new NativeFormVersion { Id = versionId, ActivityId = activity, Kind = "initial", Version = 1, Revision = 1, Status = "published", Content = JsonSerializer.Serialize(content, new JsonSerializerOptions(JsonSerializerDefaults.Web)), CreatedBy = admin.Id, CreatedAt = submitted.AddDays(-1) };
        db.Add(form); await db.SaveChangesAsync();
    }
    if (!await db.Set<ActivityCompletion>().AnyAsync(x => x.UserId == student.Id && x.ActivityId == activity))
    {
        var protection = DataProtectionProvider.Create(new DirectoryInfo(Path.GetFullPath("local-data/keys-test")), builder => builder.SetApplicationName("Reconexao"));
        var protectedAnswers = protection.CreateProtector("Reconexao.NativeForms.v1").Protect("{\"q1\":[\"FICTICIO_E2E\"]}");
        var submission = new NativeSubmission { Id = Guid.NewGuid(), FormVersionId = versionId, UserId = student.Id, ProtectedAnswers = protectedAnswers, Revision = 1, SubmittedAt = submitted, UpdatedAt = submitted };
        db.Add(submission); await db.SaveChangesAsync();
        db.Add(new ActivityCompletion { UserId = student.Id, ActivityId = activity, Kind = "initial", NativeSubmissionId = submission.Id, SubmittedAt = submitted, AcceptedAt = submitted }); await db.SaveChangesAsync();
    }
    await transaction.CommitAsync(); Console.WriteLine("Fixture nativa sintética preparada apenas no Test; não é instrumento oficial nem seed Dev.");
}
catch { Console.Error.WriteLine("Fixture Test não executada; detalhes privados suprimidos."); Environment.ExitCode = 1; }
