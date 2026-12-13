using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Reconexao.Api;

// Fixture SINTÉTICA do 3FM somente para o ambiente Test (E2E com API real).
// Dimensões, vínculos e pilares são fictícios e não representam o instrumento oficial.
internal static class ThreeFmE2EFixture
{
    private const string Activity = "FICTICIO_E2E_3FM";
    private static readonly Guid RegistrationId = Guid.Parse("d0420000-0000-4000-8000-0000000003f0");
    private static readonly Guid VersionId = Guid.Parse("d0420000-0000-4000-8000-0000000003f1");
    private static readonly string[] Scale = ["Nunca", "Raramente", "Às vezes", "Frequentemente", "Sempre"];
    private static string Q(int i) => "q" + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
    private static string Dimension(int i) => i <= 12 ? "d1" : i <= 20 ? "d2" : i <= 26 ? "d3" : i <= 34 ? "d4" : "d5";
    private static string Pillar(int i) => i <= 10 ? "fe" : i <= 20 ? "forma" : i <= 30 ? "forca" : "mudanca";
    // Pilares sintéticos: Fé 85%, Forma 72,5%, Força 67,5%, Mudança 50%.
    private static int Score(int i) => i switch { <= 8 => 4, <= 10 => 1, <= 17 => 4, 18 => 1, <= 20 => 0, <= 29 => 3, 30 => 0, _ => 2 };

    public static async Task Cleanup(FoundationDbContext db)
    {
        var form = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleOrDefaultAsync(f => f.Id == RegistrationId);
        if (form is null) return;
        if (form.ActivityId != Activity || form.Kind != ThreeFm.Kind) throw new InvalidOperationException();
        await db.Database.ExecuteSqlRawAsync("SET LOCAL reconexao.threefm_test_cleanup = 'on'");
        var forms = db.Set<GoogleFormRegistration>().Where(f => f.ActivityId == Activity).Select(f => f.Id);
        var completions = db.Set<GoogleActivityCompletion>().Where(c => c.ActivityId == Activity);
        await db.Set<ThreeFmResult>().Where(r => r.ActivityId == Activity).ExecuteDeleteAsync();
        await db.Set<PointAward>().Where(p => completions.Any(c => c.Id == p.CompletionId)).ExecuteDeleteAsync();
        await completions.ExecuteDeleteAsync();
        await db.Set<ThreeFmVersion>().Where(v => forms.Contains(v.RegistrationId)).ExecuteDeleteAsync();
        await db.Set<ThreeFmDraft>().Where(v => forms.Contains(v.RegistrationId)).ExecuteDeleteAsync();
        var responses = db.Set<GoogleImportedResponse>().Where(r => forms.Contains(r.RegistrationId)).Select(r => r.Id);
        await db.Set<GoogleResponseRevision>().Where(r => responses.Contains(r.ResponseId)).ExecuteDeleteAsync();
        await db.Set<GoogleImportedResponse>().Where(r => forms.Contains(r.RegistrationId)).ExecuteDeleteAsync();
        await db.Set<GoogleFormRegistration>().Where(f => f.ActivityId == Activity).ExecuteDeleteAsync();
        await db.Set<GoogleActivityDefinition>().Where(d => d.ActivityId == Activity).ExecuteDeleteAsync();
    }

    public static async Task Prepare(FoundationDbContext db, AppUser admin, AppUser student)
    {
        if (await db.Set<GoogleActivityDefinition>().AnyAsync(d => d.Kind == ThreeFm.Kind && d.ActivityId != Activity)) throw new InvalidOperationException();
        if (await db.Set<GoogleFormRegistration>().AnyAsync(f => f.Id == RegistrationId)) return;
        var registeredAt = DateTimeOffset.UtcNow.AddDays(-20);
        var snapshot = JsonSerializer.Serialize(new
        {
            formId = Activity, info = new { title = "3FM SINTÉTICO — fixture E2E, não oficial" },
            responderUri = "https://docs.google.com/forms/d/e/FICTICIO_E2E_3FM/viewform", settings = new { emailCollectionType = "VERIFIED" },
            items = Enumerable.Range(1, ThreeFmEngine.QuestionCount).Select(i => new
            {
                title = "Pergunta sintética " + i,
                questionItem = new { question = new { questionId = Q(i), required = true, choiceQuestion = new { type = "RADIO", options = Scale.Select(v => new { value = v }) } } }
            })
        });
        db.Add(new GoogleActivityDefinition { ActivityId = Activity, Kind = ThreeFm.Kind });
        var form = new GoogleFormRegistration { Id = RegistrationId, ActivityId = Activity, FormId = Activity, Version = 1, Kind = ThreeFm.Kind, Snapshot = snapshot,
            SnapshotHash = GoogleFormsImporter.SnapshotHash(JsonSerializer.Deserialize<JsonElement>(snapshot)), Status = "active", RegisteredBy = admin.Id,
            RegisteredAt = registeredAt, NextSyncAt = DateTimeOffset.UtcNow.AddDays(1) };
        db.Add(form);
        var definition = new ThreeFmDefinition(true,
            Enumerable.Range(1, 5).Select(i => new ThreeFmDimension("d" + i, "Dimensão sintética " + i)).ToArray(), ThreeFmEngine.ApprovedBands,
            Enumerable.Range(1, ThreeFmEngine.QuestionCount).Select(i => new ThreeFmQuestion(Q(i), Dimension(i), Pillar(i), 1m, false,
                Scale.Select((v, s) => new ThreeFmOption(v, s)).ToArray())).ToArray(), []);
        if (ThreeFmEngine.Validate(definition, ThreeFmEngine.ReadInstrument(snapshot)).Count > 0) throw new InvalidOperationException();
        var canonical = ThreeFmEngine.Canonical(definition);
        var version = new ThreeFmVersion { Id = VersionId, RegistrationId = RegistrationId, Number = 1, Definition = canonical, DefinitionHash = ThreeFmEngine.Hash(canonical),
            FormSnapshotHash = form.SnapshotHash, Synthetic = true, PublishedBy = admin.Id, PublishedAt = registeredAt.AddHours(1) };
        db.Add(version);
        await db.SaveChangesAsync();

        var submitted = DateTimeOffset.UtcNow.AddDays(-2);
        var payload = JsonSerializer.SerializeToElement(new
        {
            responseId = Activity + "_A", createTime = submitted, lastSubmittedTime = submitted, respondentEmail = "ficticio@example.test",
            answers = Enumerable.Range(1, ThreeFmEngine.QuestionCount).ToDictionary(Q, i => new { textAnswers = new { answers = new[] { new { value = Scale[Score(i)] } } } })
        });
        var calculation = ThreeFm.Evaluate(version, form, payload);
        using var vault = new GoogleVault(new EphemeralDataProtectionProvider());
        var response = new GoogleImportedResponse { RegistrationId = RegistrationId, ResponseId = Activity + "_A", ContentHash = GoogleFormsImporter.ResponseHash(payload),
            ProtectedResponse = vault.Protect(payload.GetRawText(), "form-response"), AssociatedUserId = student.Id, State = "associated", CreatedAt = submitted,
            SubmittedAt = submitted, ReceivedAt = DateTimeOffset.UtcNow, ProcessedAt = DateTimeOffset.UtcNow };
        db.Add(response); await db.SaveChangesAsync();
        var revision = new GoogleResponseRevision { ResponseId = response.Id, ContentHash = response.ContentHash, ProtectedResponse = response.ProtectedResponse, SubmittedAt = submitted, ObservedAt = DateTimeOffset.UtcNow };
        db.Add(revision); await db.SaveChangesAsync();
        var completion = new GoogleActivityCompletion { UserId = student.Id, ActivityId = Activity, Kind = ThreeFm.Kind, RegistrationId = RegistrationId, RevisionId = revision.Id, SubmittedAt = submitted, AcceptedAt = submitted.AddMinutes(5) };
        db.Add(completion); await db.SaveChangesAsync();
        var json = JsonSerializer.Serialize(calculation, ThreeFmEngine.Json);
        db.Add(new ThreeFmResult { CompletionId = completion.Id, UserId = student.Id, ActivityId = Activity, RegistrationId = RegistrationId, RevisionId = revision.Id,
            VersionId = VersionId, Calculation = json, CalculationHash = ThreeFmEngine.Hash(json), CalculatedAt = completion.AcceptedAt });
        db.Add(new PointAward { UserId = student.Id, Kind = ThreeFm.Kind, EventKey = Activity, CompletionId = completion.Id, Points = ThreeFm.AwardPoints, GrantedAt = completion.AcceptedAt });
        await db.SaveChangesAsync();
    }
}
