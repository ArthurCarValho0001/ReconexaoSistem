using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Npgsql;
using Reconexao.Api;

const string activity = "FICTICIO_E2E_INITIAL_P03";
var registrationId = Guid.Parse("d0420000-0000-4000-8000-000000000003");
try
{
    if (args.Length != 1 || args[0] is not ("prepare" or "cleanup")) throw new InvalidOperationException();
    if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") != "Test") throw new InvalidOperationException();
    using var config = JsonDocument.Parse(File.ReadAllText("local-data/test.json"));
    var connection = config.RootElement.GetProperty("connection").GetString()!;
    var target = new NpgsqlConnectionStringBuilder(connection);
    if (target.Host != "127.0.0.1" || target.Port != 55433 || target.Database != "reconexao_test" || target.Username != "reconexao_test_app") throw new InvalidOperationException();
    await using var db = new FoundationDbContext(new DbContextOptionsBuilder<FoundationDbContext>().UseNpgsql(connection).Options);
    await using var transaction = await db.Database.BeginTransactionAsync();
    var form = await db.Set<GoogleFormRegistration>().SingleOrDefaultAsync(f => f.Id == registrationId);
    if (form is not null && (form.ActivityId != activity || form.FormId != activity || form.Kind != "initial" || form.Version != 1)) throw new InvalidOperationException();
    if (args[0] == "cleanup")
    {
        await ThreeFmE2EFixture.Cleanup(db);
        if (form is not null)
        {
            await db.Set<GoogleActivityCompletion>().Where(c => c.RegistrationId == registrationId).ExecuteDeleteAsync();
            var ids = db.Set<GoogleImportedResponse>().Where(r => r.RegistrationId == registrationId).Select(r => r.Id);
            await db.Set<GoogleResponseRevision>().Where(r => ids.Contains(r.ResponseId)).ExecuteDeleteAsync();
            await db.Set<GoogleImportedResponse>().Where(r => r.RegistrationId == registrationId).ExecuteDeleteAsync();
            await db.Set<GoogleFormRegistration>().Where(f => f.Id == registrationId).ExecuteDeleteAsync();
            if (!await db.Set<GoogleFormRegistration>().AnyAsync(f => f.ActivityId == activity))
                await db.Set<GoogleActivityDefinition>().Where(d => d.ActivityId == activity).ExecuteDeleteAsync();
        }
        await transaction.CommitAsync(); Console.WriteLine("Fixture inicial E2E removida somente do Test; dev nao acessado."); return;
    }
    if (await db.Set<GoogleActivityDefinition>().AnyAsync(d => d.Kind == "initial" && d.ActivityId != activity)) throw new InvalidOperationException();
    var admin = await db.Users.SingleAsync(u => u.Email == "admin@example.test" && u.Role == "admin");
    var student = await db.Users.SingleAsync(u => u.Email == "aluno.a@example.test" && u.Role == "aluno");
    var submitted = DateTimeOffset.UtcNow.AddDays(-31);
    if (form is null)
    {
        var snapshot = JsonSerializer.Serialize(new { formId = activity, responderUri = "https://docs.google.com/forms/d/e/FICTICIO_E2E/viewform", settings = new { emailCollectionType = "VERIFIED" }, items = Enumerable.Range(1, 5).Select(i => new { questionItem = new { question = new { questionId = "q" + i, required = true, textQuestion = new { } } } }) });
        db.Add(new GoogleActivityDefinition { ActivityId = activity, Kind = "initial" });
        form = new GoogleFormRegistration { Id = registrationId, ActivityId = activity, FormId = activity, Version = 1, Kind = "initial", Snapshot = snapshot, SnapshotHash = GoogleFormsImporter.SnapshotHash(JsonSerializer.Deserialize<JsonElement>(snapshot)), Status = "active", RegisteredBy = admin.Id, RegisteredAt = submitted.AddDays(-1), NextSyncAt = DateTimeOffset.UtcNow.AddDays(1) };
        db.Add(form); await db.SaveChangesAsync();
    }
    if (!await db.Set<GoogleActivityCompletion>().AnyAsync(c => c.UserId == student.Id && c.ActivityId == activity))
    {
        using var vault = new GoogleVault(new EphemeralDataProtectionProvider());
        var payload = JsonSerializer.SerializeToElement(new { responseId = activity, createTime = submitted, lastSubmittedTime = submitted, respondentEmail = "ficticio@example.test", answers = Enumerable.Range(1, 5).ToDictionary(i => "q" + i, _ => new { textAnswers = new { answers = new[] { new { value = "FICTICIO_E2E" } } } }) });
        var response = new GoogleImportedResponse { RegistrationId = registrationId, ResponseId = activity, ContentHash = GoogleFormsImporter.ResponseHash(payload), ProtectedResponse = vault.Protect(payload.GetRawText(), "form-response"), AssociatedUserId = student.Id, State = "associated", CreatedAt = submitted, SubmittedAt = submitted, ReceivedAt = DateTimeOffset.UtcNow, ProcessedAt = DateTimeOffset.UtcNow };
        db.Add(response); await db.SaveChangesAsync();
        var revision = new GoogleResponseRevision { ResponseId = response.Id, ContentHash = response.ContentHash, ProtectedResponse = response.ProtectedResponse, SubmittedAt = submitted, ObservedAt = DateTimeOffset.UtcNow };
        db.Add(revision); await db.SaveChangesAsync();
        db.Add(new GoogleActivityCompletion { UserId = student.Id, ActivityId = activity, Kind = "initial", RegistrationId = registrationId, RevisionId = revision.Id, SubmittedAt = submitted, AcceptedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
    }
    await ThreeFmE2EFixture.Prepare(db, admin, student);
    await transaction.CommitAsync(); Console.WriteLine("Fixture inicial sintetica preparada somente no Test para regressao E2E; nao e prova Google nem seed dev.");
}
catch { Console.Error.WriteLine("Fixture Test nao executada; detalhes privados suprimidos."); Environment.ExitCode = 1; }
