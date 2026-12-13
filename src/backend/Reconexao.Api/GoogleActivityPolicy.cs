using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public static class GoogleActivityPolicy
{
    public static async Task RecordFirstCompletion(FoundationDbContext db, GoogleFormRegistration form, GoogleImportedResponse response, GoogleResponseRevision revision, CancellationToken cancellation, JsonElement? raw = null)
    {
        if (form.Kind == "proof" || response.State != "associated" || response.AssociatedUserId is null) return;
        await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"GoogleActivityDefinition\" (\"ActivityId\", \"Kind\") VALUES ({form.ActivityId}, {form.Kind}) ON CONFLICT (\"ActivityId\") DO NOTHING", cancellation);
        if (!await db.Set<GoogleActivityDefinition>().AsNoTracking().AnyAsync(x => x.ActivityId == form.ActivityId && x.Kind == form.Kind, cancellation)) throw new GoogleIntegrationException("activity_kind_conflict");
        // 3FM: o cálculo acontece antes da conclusão, na mesma transação da importação;
        // qualquer falha desfaz resultado, conclusão e pontos juntos.
        (ThreeFmVersion Version, ThreeFmCalculation Calculation)? threeFm = form.Kind == ThreeFm.Kind ? await ThreeFm.Prepare(db, form, raw, cancellation) : null;
        var acceptedAt = DateTimeOffset.UtcNow;
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO \"GoogleActivityCompletion\" (\"UserId\", \"ActivityId\", \"Kind\", \"RegistrationId\", \"RevisionId\", \"SubmittedAt\", \"AcceptedAt\") VALUES ({response.AssociatedUserId}, {form.ActivityId}, {form.Kind}, {form.Id}, {revision.Id}, {response.SubmittedAt}, {acceptedAt}) ON CONFLICT (\"UserId\", \"ActivityId\") DO NOTHING", cancellation);
        if (inserted == 1)
        {
            if (threeFm is { } prepared) await ThreeFm.RecordResult(db, form, response.AssociatedUserId, revision, prepared.Version, prepared.Calculation, cancellation);
            await Points.AwardNewFormCompletion(db, response.AssociatedUserId, form, revision.Id, cancellation);
            GoogleIntegration.Audit(db, "activity_first_completion_recorded", response.AssociatedUserId);
        }
    }
}
