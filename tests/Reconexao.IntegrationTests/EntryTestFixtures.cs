using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Reconexao.Api;

namespace Reconexao.IntegrationTests;

internal static class EntryTestFixtures
{
    public static async Task<Guid> InitialCompletion(FoundationDbContext db, string userId, string adminId, string activity, DateTimeOffset submitted)
    {
        var definition = await db.Set<ActivityDefinition>().SingleOrDefaultAsync(x => x.ActivityId == activity);
        if (definition is null) db.Add(new ActivityDefinition { ActivityId = activity, Kind = "initial" });
        var form = await db.Set<LegacyFormVersion>().SingleOrDefaultAsync(x => x.ActivityId == activity && x.Version == 1);
        if (form is null)
        {
            var questions = Enumerable.Range(1, 5).Select(i => new { questionItem = new { question = new { questionId = "q" + i, required = true, textQuestion = new { } } } });
            var formId = "FICTICIO_INITIAL_" + Guid.NewGuid().ToString("N");
            var snapshot = JsonSerializer.Serialize(new { fixture = "LEGACY_ARCHIVE_TEST_ONLY", items = questions });
            form = new LegacyFormVersion { Id = Guid.NewGuid(), ActivityId = activity, Version = 1, Kind = "initial", FormId = formId, Snapshot = snapshot, SnapshotHash = ActivityData.Hash(snapshot), Status = "active", RegisteredBy = adminId, RegisteredAt = submitted.AddDays(-1), NextSyncAt = DateTimeOffset.UtcNow.AddDays(1) };
            db.Add(form); await db.SaveChangesAsync();
        }
        var responseId = "FICTICIO_INITIAL_" + Guid.NewGuid().ToString("N");
        var payload = JsonSerializer.Serialize(new { responseId, createTime = submitted, lastSubmittedTime = submitted, answers = Enumerable.Range(1, 5).ToDictionary(i => "q" + i, i => new { textAnswers = new { answers = new[] { new { value = "FICTICIO" } } } }) });
        var response = new LegacyImportedResponse { RegistrationId = form.Id, ResponseId = responseId, ContentHash = ActivityData.Hash(payload), ProtectedResponse = "FICTICIO_ARCHIVED_CIPHERTEXT", AssociatedUserId = userId, State = "associated", CreatedAt = submitted, SubmittedAt = submitted, ReceivedAt = DateTimeOffset.UtcNow, ProcessedAt = DateTimeOffset.UtcNow };
        db.Add(response); await db.SaveChangesAsync();
        var revision = new LegacyResponseRevision { ResponseId = response.Id, ContentHash = response.ContentHash, ProtectedResponse = response.ProtectedResponse, SubmittedAt = submitted, ObservedAt = DateTimeOffset.UtcNow };
        db.Add(revision); await db.SaveChangesAsync();
        db.Add(new ActivityCompletion { UserId = userId, ActivityId = activity, Kind = "initial", RegistrationId = form.Id, RevisionId = revision.Id, SubmittedAt = submitted, AcceptedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(); return form.Id;
    }

    public static async Task RemoveOwned(FoundationDbContext db, IEnumerable<string> users, IEnumerable<Guid> registrations)
    {
        var ids = users.ToArray(); var forms = registrations.ToArray();
        var nativeForms = db.Set<NativeFormVersion>().Where(x => ids.Contains(x.CreatedBy));
        var nativeActivities = await nativeForms.Select(x => x.ActivityId).Distinct().ToListAsync();
        var activities = await db.Set<LegacyFormVersion>().Where(x => forms.Contains(x.Id)).Select(x => x.ActivityId).Distinct().ToListAsync();
        var completions = db.Set<ActivityCompletion>().Where(x => ids.Contains(x.UserId) || x.RegistrationId.HasValue && forms.Contains(x.RegistrationId.Value));
        await db.Set<PointAward>().Where(x => completions.Any(fact => fact.Id == x.CompletionId)).ExecuteDeleteAsync();
        await completions.ExecuteDeleteAsync();
        await db.Set<NativeSubmission>().Where(x => ids.Contains(x.UserId) || nativeForms.Any(f => f.Id == x.FormVersionId)).ExecuteDeleteAsync();
        await db.Set<NativeFormAudit>().Where(x => ids.Contains(x.ActorId)).ExecuteDeleteAsync();
        await nativeForms.ExecuteDeleteAsync();
        var responses = db.Set<LegacyImportedResponse>().Where(x => forms.Contains(x.RegistrationId)).Select(x => x.Id);
        await db.Set<LegacyResponseRevision>().Where(x => responses.Contains(x.ResponseId)).ExecuteDeleteAsync();
        await db.Set<LegacyImportedResponse>().Where(x => forms.Contains(x.RegistrationId)).ExecuteDeleteAsync();
        await db.Set<LegacyFormVersion>().Where(x => forms.Contains(x.Id)).ExecuteDeleteAsync();
        foreach (var activity in activities.Concat(nativeActivities).Distinct())
            if (!await db.Set<LegacyFormVersion>().AnyAsync(x => x.ActivityId == activity)) await db.Set<ActivityDefinition>().Where(x => x.ActivityId == activity).ExecuteDeleteAsync();
    }
}
