using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reconexao.Api;

namespace Reconexao.IntegrationTests;

internal static class EntryTestFixtures
{
    public static async Task<Guid> InitialCompletion(FoundationDbContext db, GoogleVault vault, string userId, string adminId, string activity, DateTimeOffset submitted)
    {
        var definition = await db.Set<GoogleActivityDefinition>().SingleOrDefaultAsync(x => x.ActivityId == activity);
        if (definition is null) db.Add(new GoogleActivityDefinition { ActivityId = activity, Kind = "initial" });
        var form = await db.Set<GoogleFormRegistration>().SingleOrDefaultAsync(x => x.ActivityId == activity && x.Version == 1);
        if (form is null)
        {
            var questions = Enumerable.Range(1, 5).Select(i => new { questionItem = new { question = new { questionId = "q" + i, required = true, textQuestion = new { } } } });
            var formId = "FICTICIO_INITIAL_" + Guid.NewGuid().ToString("N");
            var snapshot = JsonSerializer.Serialize(new { formId, responderUri = "https://docs.google.com/forms/d/e/FICTICIO_INITIAL/viewform", settings = new { emailCollectionType = "VERIFIED" }, items = questions });
            form = new GoogleFormRegistration { Id = Guid.NewGuid(), ActivityId = activity, Version = 1, Kind = "initial", FormId = formId, Snapshot = snapshot, SnapshotHash = GoogleFormsImporter.SnapshotHash(JsonSerializer.Deserialize<JsonElement>(snapshot)), Status = "active", RegisteredBy = adminId, RegisteredAt = submitted.AddDays(-1), NextSyncAt = DateTimeOffset.UtcNow.AddDays(1) };
            db.Add(form); await db.SaveChangesAsync();
        }
        var responseId = "FICTICIO_INITIAL_" + Guid.NewGuid().ToString("N");
        var payload = JsonSerializer.Serialize(new { responseId, createTime = submitted, lastSubmittedTime = submitted, answers = Enumerable.Range(1, 5).ToDictionary(i => "q" + i, i => new { textAnswers = new { answers = new[] { new { value = "FICTICIO" } } } }) });
        var response = new GoogleImportedResponse { RegistrationId = form.Id, ResponseId = responseId, ContentHash = GoogleIntegration.Hash(payload), ProtectedResponse = vault.Protect(payload, "form-response"), AssociatedUserId = userId, State = "associated", CreatedAt = submitted, SubmittedAt = submitted, ReceivedAt = DateTimeOffset.UtcNow, ProcessedAt = DateTimeOffset.UtcNow };
        db.Add(response); await db.SaveChangesAsync();
        var revision = new GoogleResponseRevision { ResponseId = response.Id, ContentHash = response.ContentHash, ProtectedResponse = response.ProtectedResponse, SubmittedAt = submitted, ObservedAt = DateTimeOffset.UtcNow };
        db.Add(revision); await db.SaveChangesAsync();
        db.Add(new GoogleActivityCompletion { UserId = userId, ActivityId = activity, Kind = "initial", RegistrationId = form.Id, RevisionId = revision.Id, SubmittedAt = submitted, AcceptedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(); return form.Id;
    }

    public static async Task RemoveOwned(FoundationDbContext db, IEnumerable<string> users, IEnumerable<Guid> registrations)
    {
        var ids = users.ToArray(); var forms = registrations.ToArray();
        var activities = await db.Set<GoogleFormRegistration>().Where(x => forms.Contains(x.Id)).Select(x => x.ActivityId).Distinct().ToListAsync();
        var completions = db.Set<GoogleActivityCompletion>().Where(x => ids.Contains(x.UserId) || x.RegistrationId.HasValue && forms.Contains(x.RegistrationId.Value));
        await db.Set<PointAward>().Where(x => completions.Any(fact => fact.Id == x.CompletionId)).ExecuteDeleteAsync();
        await completions.ExecuteDeleteAsync();
        var responses = db.Set<GoogleImportedResponse>().Where(x => forms.Contains(x.RegistrationId)).Select(x => x.Id);
        await db.Set<GoogleResponseRevision>().Where(x => responses.Contains(x.ResponseId)).ExecuteDeleteAsync();
        await db.Set<GoogleImportedResponse>().Where(x => forms.Contains(x.RegistrationId)).ExecuteDeleteAsync();
        await db.Set<GoogleFormRegistration>().Where(x => forms.Contains(x.Id)).ExecuteDeleteAsync();
        foreach (var activity in activities)
            if (!await db.Set<GoogleFormRegistration>().AnyAsync(x => x.ActivityId == activity)) await db.Set<GoogleActivityDefinition>().Where(x => x.ActivityId == activity).ExecuteDeleteAsync();
    }
}
