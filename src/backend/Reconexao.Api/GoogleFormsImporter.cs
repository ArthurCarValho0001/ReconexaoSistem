using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed record GoogleSyncResult(string Status, int Imported, int Revised, int Unchanged, int Pending);

public sealed class GoogleFormsImporter(FoundationDbContext db, GoogleVault vault, IGoogleTransport google, IConfiguration config)
{
    private static readonly TimeZoneInfo Brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    public static bool Verified(JsonElement snapshot) => snapshot.ValueKind == JsonValueKind.Object &&
        snapshot.TryGetProperty("settings", out var settings) && GoogleTransport.String(settings, "emailCollectionType") == "VERIFIED";
    public static bool Supported(JsonElement snapshot, bool five)
    {
        if (snapshot.ValueKind != JsonValueKind.Object || !snapshot.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return false;
        var questions = items.EnumerateArray().ToArray();
        if (questions.Length == 0 || (five && questions.Length != 5)) return false;
        foreach (var item in questions)
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("questionItem", out var qi) ||
                qi.ValueKind != JsonValueKind.Object || !qi.TryGetProperty("question", out var q) ||
                string.IsNullOrWhiteSpace(GoogleTransport.String(q, "questionId")) ||
                (five && (!q.TryGetProperty("required", out var required) || required.ValueKind != JsonValueKind.True))) return false;
            if (q.TryGetProperty("fileUploadQuestion", out _) || q.TryGetProperty("rowQuestion", out _)) return false;
            if (q.TryGetProperty("choiceQuestion", out var choice) &&
                (choice.ValueKind != JsonValueKind.Object || !choice.TryGetProperty("options", out var options) ||
                 options.ValueKind != JsonValueKind.Array || options.EnumerateArray().Any(x => x.ValueKind != JsonValueKind.Object ||
                     x.TryGetProperty("goToAction", out _) || x.TryGetProperty("goToSectionId", out _)))) return false;
        }
        return true;
    }
    public static string SnapshotHash(JsonElement snapshot)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            foreach (var key in new[] { "items", "settings" })
            {
                writer.WritePropertyName(key);
                if (snapshot.TryGetProperty(key, out var value)) Canonical(writer, value); else writer.WriteNullValue();
            }
            writer.WriteEndObject();
        }
        return GoogleIntegration.Hash(Encoding.UTF8.GetString(stream.ToArray()));
    }
    public static string ResponseHash(JsonElement response)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream)) Canonical(writer, response);
        return GoogleIntegration.Hash(Encoding.UTF8.GetString(stream.ToArray()));
    }
    private static void Canonical(Utf8JsonWriter writer, JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            writer.WriteStartObject();
            foreach (var property in value.EnumerateObject().OrderBy(x => x.Name, StringComparer.Ordinal)) { writer.WritePropertyName(property.Name); Canonical(writer, property.Value); }
            writer.WriteEndObject();
        }
        else if (value.ValueKind == JsonValueKind.Array) { writer.WriteStartArray(); foreach (var item in value.EnumerateArray()) Canonical(writer, item); writer.WriteEndArray(); }
        else value.WriteTo(writer);
    }
    private async Task<string> Access(CancellationToken cancellation, bool force = false)
    {
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504003)", cancellation);
        var owner = await db.Set<GoogleOwnerAuthorization>().SingleOrDefaultAsync(x => x.Id == 1, cancellation);
        if (owner is not null) await db.Entry(owner).ReloadAsync(cancellation);
        if (owner is null || owner.Status != "authorized") throw new GoogleIntegrationException("reauthorization_required");
        var tokens = JsonSerializer.Deserialize<GoogleTokens>(vault.Unprotect(owner.ProtectedTokens, "owner-tokens"))!;
        if (force || tokens.ExpiresAt <= DateTimeOffset.UtcNow.AddMinutes(1))
        {
            tokens = await google.Refresh(GoogleIntegration.Client(config, "owner"), tokens, cancellation);
            owner.ProtectedTokens = vault.Protect(JsonSerializer.Serialize(tokens), "owner-tokens");
            GoogleIntegration.Audit(db, "owner_token_refreshed");
            await db.SaveChangesAsync(cancellation);
        }
        return tokens.AccessToken;
    }
    private async Task<JsonElement> AuthorizedGet(string path, CancellationToken cancellation)
    {
        var token = await Access(cancellation);
        try { return await google.Get(path, token, cancellation); }
        catch (GoogleIntegrationException exception) when (exception.Code == "reauthorization_required")
        { return await google.Get(path, await Access(cancellation, true), cancellation); }
    }
    public async Task<JsonElement> ReadSnapshot(string formId, CancellationToken cancellation)
    {
        var snapshot = await AuthorizedGet("/v1/forms/" + Uri.EscapeDataString(formId), cancellation);
        if (GoogleTransport.String(snapshot, "formId") != formId) throw new GoogleIntegrationException("resource_mismatch");
        return snapshot;
    }
    private Task<GoogleFormRegistration?> LockRegistration(Guid id, CancellationToken cancellation) =>
        db.Set<GoogleFormRegistration>()
            .FromSqlInterpolated($"SELECT * FROM \"GoogleFormRegistration\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellation);

    public async Task<GoogleSyncResult> Sync(Guid id, CancellationToken cancellation)
    {
        if (!GoogleIntegration.Enabled(config)) throw new GoogleIntegrationException("not_configured");
        string? failure = null;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var form = await LockRegistration(id, cancellation);
        if (form is null) return new("not_found", 0, 0, 0, 0);
        if (form.Status != "active") return new(form.Status, 0, 0, 0, 0);
        await transaction.CreateSavepointAsync("before_import", cancellation);
        try
        {
            // 3FM só é importado com metodologia publicada; as respostas permanecem no Google até a publicação.
            ThreeFmVersion? methodology = null;
            if (form.Kind == ThreeFm.Kind && (methodology = await ThreeFm.Published(db, form.Id, cancellation)) is null)
            {
                form.LastError = "methodology_unpublished"; form.NextSyncAt = DateTimeOffset.UtcNow.AddMinutes(5);
                await db.SaveChangesAsync(cancellation); await transaction.CommitAsync(cancellation);
                return new("methodology_unpublished", 0, 0, 0, 0);
            }
            var snapshot = await ReadSnapshot(form.FormId, cancellation);
            if (!Verified(snapshot) || !Supported(snapshot, form.Kind is "proof" or "day") || SnapshotHash(snapshot) != form.SnapshotHash)
            {
                form.Status = "quarantined"; form.LastError = "schema_or_identity_configuration_changed";
                GoogleIntegration.Audit(db, "form_quarantined"); await db.SaveChangesAsync(cancellation); await transaction.CommitAsync(cancellation);
                return new(form.Status, 0, 0, 0, 0);
            }
            var latestSubmission = DateTimeOffset.UtcNow.AddMinutes(2);
            var maxTimestamp = form.Watermark <= latestSubmission ? form.Watermark : null;
            var full = maxTimestamp is null || form.LastCompleteScanAt is null || form.LastCompleteScanAt < DateTimeOffset.UtcNow.AddDays(-1);
            var filter = !full && maxTimestamp.HasValue ? "timestamp >= " + maxTimestamp.Value.AddMinutes(-2).UtcDateTime.ToString("O") : null;
            string? pageToken = null;
            var seenTokens = new HashSet<string>(StringComparer.Ordinal);
            var imported = 0; var revised = 0; var unchanged = 0; var pending = 0;
            for (var page = 0; ; page++)
            {
                if (page >= 1000) throw new GoogleIntegrationException("scan_limit_reached");
                var path = "/v1/forms/" + Uri.EscapeDataString(form.FormId) + "/responses?pageSize=100";
                if (filter is not null) path += "&filter=" + Uri.EscapeDataString(filter);
                if (pageToken is not null) path += "&pageToken=" + Uri.EscapeDataString(pageToken);
                var result = await AuthorizedGet(path, cancellation);
                ValidatePage(result);
                if (result.TryGetProperty("responses", out var responses))
                {
                    foreach (var response in responses.EnumerateArray())
                    {
                        var responseId = GoogleTransport.String(response, "responseId");
                        if (string.IsNullOrWhiteSpace(responseId) || responseId.Length > 300 ||
                            !DateTimeOffset.TryParse(GoogleTransport.String(response, "createTime"), out var created) ||
                            !DateTimeOffset.TryParse(GoogleTransport.String(response, "lastSubmittedTime"), out var submitted)) throw new GoogleIntegrationException("response_invalid");
                        created = created.ToUniversalTime(); submitted = submitted.ToUniversalTime();
                        if (submitted < created) throw new GoogleIntegrationException("response_invalid");
                        if (submitted <= latestSubmission && (maxTimestamp is null || submitted > maxTimestamp)) maxTimestamp = submitted;
                        var hash = ResponseHash(response);
                        var existing = await db.Set<GoogleImportedResponse>().SingleOrDefaultAsync(x => x.RegistrationId == id && x.ResponseId == responseId, cancellation);
                        var firstObservation = existing is null;
                        if (existing is not null && existing.ContentHash == hash)
                        {
                            if (existing.State == "edited_policy_pending" && existing.AssociatedUserId is null)
                            {
                                var revisions = await db.Set<GoogleResponseRevision>().AsNoTracking().Where(x => x.ResponseId == existing.Id)
                                    .Take(2).ToListAsync(cancellation);
                                if (revisions.Count == 1 && revisions[0].ContentHash == hash)
                                {
                                    var reassessed = await Association(form, snapshot, response, created, submitted, methodology, cancellation);
                                    if (reassessed.State == "associated")
                                    {
                                        existing.State = reassessed.State; existing.AssociatedUserId = reassessed.User;
                                        existing.ProcessedAt = DateTimeOffset.UtcNow;
                                        GoogleIntegration.Audit(db, "response_timestamp_precision_reassessed");
                                        await db.SaveChangesAsync(cancellation);
                                        await GoogleActivityPolicy.RecordFirstCompletion(db, form, existing, revisions[0], cancellation, response);
                                    }
                                }
                            }
                            unchanged++; continue;
                        }
                        if (existing is not null && submitted < existing.SubmittedAt)
                        {
                            if (await db.Set<GoogleResponseRevision>().AnyAsync(x => x.ResponseId == existing.Id && x.SubmittedAt == submitted && x.ContentHash == hash, cancellation))
                            { unchanged++; continue; }
                            db.Add(new GoogleResponseRevision { ResponseId = existing.Id, ContentHash = hash,
                                ProtectedResponse = vault.Protect(response.GetRawText(), "form-response"), SubmittedAt = submitted, ObservedAt = DateTimeOffset.UtcNow });
                            existing.State = "edited_policy_pending"; existing.AssociatedUserId = null; existing.ProcessedAt = DateTimeOffset.UtcNow;
                            GoogleIntegration.Audit(db, "response_stale_revision_observed");
                            revised++; pending++; await db.SaveChangesAsync(cancellation); continue;
                        }
                        var (state, user) = await Association(form, snapshot, response, created, submitted, methodology, cancellation);
                        if (existing is not null) { state = "edited_policy_pending"; user = null; revised++; }
                        else
                        {
                            existing = new() { RegistrationId = id, ResponseId = responseId, ContentHash = "", ProtectedResponse = "", State = "", CreatedAt = created, ReceivedAt = DateTimeOffset.UtcNow };
                            db.Add(existing); imported++;
                        }
                        if (state != "associated") pending++;
                        existing.ContentHash = hash; existing.ProtectedResponse = vault.Protect(response.GetRawText(), "form-response");
                        existing.AssociatedUserId = user; existing.State = state; existing.SubmittedAt = submitted; existing.ProcessedAt = DateTimeOffset.UtcNow;
                        await db.SaveChangesAsync(cancellation);
                        if (!await db.Set<GoogleResponseRevision>().AnyAsync(x => x.ResponseId == existing.Id && x.SubmittedAt == submitted && x.ContentHash == hash, cancellation))
                        {
                            var revision = new GoogleResponseRevision { ResponseId = existing.Id, ContentHash = hash, ProtectedResponse = existing.ProtectedResponse, SubmittedAt = submitted, ObservedAt = DateTimeOffset.UtcNow };
                            db.Add(revision); await db.SaveChangesAsync(cancellation);
                            if (firstObservation) await GoogleActivityPolicy.RecordFirstCompletion(db, form, existing, revision, cancellation, response);
                        }
                    }
                }
                await db.SaveChangesAsync(cancellation);
                pageToken = GoogleTransport.String(result, "nextPageToken");
                if (string.IsNullOrEmpty(pageToken)) break;
                if (!seenTokens.Add(pageToken)) throw new GoogleIntegrationException("pagination_invalid");
                await Task.Delay(350, cancellation);
            }
            var after = await ReadSnapshot(form.FormId, cancellation);
            if (SnapshotHash(after) != form.SnapshotHash) throw new GoogleIntegrationException("configuration_changed_during_scan");
            form.Watermark = maxTimestamp;
            form.LastSyncAt = DateTimeOffset.UtcNow; if (full) form.LastCompleteScanAt = DateTimeOffset.UtcNow;
            form.NextSyncAt = DateTimeOffset.UtcNow.AddMinutes(5); form.LastError = null;
            GoogleIntegration.Audit(db, "form_sync_completed"); await db.SaveChangesAsync(cancellation); await transaction.CommitAsync(cancellation);
            return new("synced", imported, revised, unchanged, pending);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { throw; }
        catch (GoogleIntegrationException exception) { failure = exception.Code; }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException or FormatException or System.Security.Cryptography.CryptographicException)
        { failure = "provider_unavailable"; }
        var observedOwner = db.ChangeTracker.Entries<GoogleOwnerAuthorization>().Select(x => (DateTimeOffset?)x.Entity.AuthorizedAt).SingleOrDefault();
        await transaction.RollbackToSavepointAsync("before_import", CancellationToken.None);
        db.ChangeTracker.Clear();
        var failed = await LockRegistration(id, CancellationToken.None);
        if (failed is not null)
        {
            failed.LastError = failure; failed.NextSyncAt = DateTimeOffset.UtcNow.AddMinutes(5);
            if (failure == "configuration_changed_during_scan") failed.Status = "quarantined";
            if (failure == "reauthorization_required")
            {
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504003)");
                var owner = await db.Set<GoogleOwnerAuthorization>().SingleOrDefaultAsync(x => x.Id == 1, CancellationToken.None);
                if (owner is not null && owner.Status == "authorized" && owner.AuthorizedAt == observedOwner) owner.Status = "reauthorization_required";
            }
            GoogleIntegration.Audit(db, "form_sync_failed"); await db.SaveChangesAsync(CancellationToken.None);
        }
        await transaction.CommitAsync(CancellationToken.None);
        return new(failure!, 0, 0, 0, 0);
    }
    internal static void ValidatePage(JsonElement page)
    {
        if (page.ValueKind != JsonValueKind.Object ||
            (page.TryGetProperty("nextPageToken", out var token) && token.ValueKind != JsonValueKind.String))
            throw new GoogleIntegrationException("response_invalid");
        if (page.TryGetProperty("responses", out var rows) &&
            (rows.ValueKind != JsonValueKind.Array || rows.EnumerateArray().Any(row => row.ValueKind != JsonValueKind.Object)))
            throw new GoogleIntegrationException("response_invalid");
    }

    private async Task<(string State, string? User)> Association(GoogleFormRegistration form, JsonElement snapshot, JsonElement response, DateTimeOffset created, DateTimeOffset submitted, ThreeFmVersion? methodology, CancellationToken cancellation)
    {
        if (created < form.RegisteredAt || submitted < form.RegisteredAt) return ("before_registration", null);
        if (submitted > DateTimeOffset.UtcNow.AddMinutes(2)) return ("invalid_timestamp", null);
        var email = GoogleTransport.String(response, "respondentEmail").ToLowerInvariant();
        if (!email.EndsWith("@gmail.com", StringComparison.Ordinal) || email.Length > 254) return ("identity_ambiguous", null);
        var link = await db.Set<GoogleIdentityLink>().AsNoTracking().SingleOrDefaultAsync(x => x.Email == email, cancellation);
        if (link is null || link.Issuer != GoogleIntegration.Issuer) return ("unlinked", null);
        if (created < link.LinkedAt || submitted < link.LinkedAt) return ("before_link", null);
        if (!SameInitialSubmission(response)) return ("edited_policy_pending", null);
        if (!response.TryGetProperty("answers", out var answers) || answers.ValueKind != JsonValueKind.Object) return ("incomplete", null);
        foreach (var item in snapshot.GetProperty("items").EnumerateArray())
        {
            var question = item.GetProperty("questionItem").GetProperty("question");
            if (!question.TryGetProperty("required", out var required) || required.ValueKind != JsonValueKind.True) continue;
            var id = GoogleTransport.String(question, "questionId");
            if (!answers.TryGetProperty(id, out var answer) || answer.ValueKind != JsonValueKind.Object ||
                !answer.TryGetProperty("textAnswers", out var text) || text.ValueKind != JsonValueKind.Object ||
                !text.TryGetProperty("answers", out var values) || values.ValueKind != JsonValueKind.Array ||
                !values.EnumerateArray().Any(x => !string.IsNullOrWhiteSpace(GoogleTransport.String(x, "value")))) return ("incomplete", null);
        }
        if (form.Kind == "day" && DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(submitted, Brasilia).DateTime) != form.DayDate) return ("outside_day", null);
        if (form.Kind is not ("proof" or "initial"))
        {
            var initial = await db.Set<GoogleActivityCompletion>().AsNoTracking().SingleOrDefaultAsync(x => x.UserId == link.UserId && x.Kind == "initial", cancellation);
            if (initial is null || submitted < initial.SubmittedAt) return ("before_initial", link.UserId);
            if (form.Kind is "common" or ThreeFm.Kind && !await db.Set<LearningGrant>().AnyAsync(grant =>
                grant.StudentId == link.UserId && grant.StartsAt <= submitted && submitted < grant.EndsAt &&
                (grant.RevokedAt == null || submitted < grant.RevokedAt), cancellation))
                return ("access_required", link.UserId);
            if ((form.ModuleId.HasValue || form.LessonId.HasValue) &&
                !await ExercisePlacement.EligibleAt(db, form, link.UserId, submitted, cancellation))
                return ("catalog_unavailable", link.UserId);
            if (form.Kind == "followup")
            {
                var due = EntryPolicy.FollowUpAvailableAt(initial.SubmittedAt);
                if (due is null) return ("calendar_time_resolution_required", link.UserId);
                if (submitted < due) return ("followup_not_available", link.UserId);
            }
        }
        if (form.Kind == ThreeFm.Kind)
        {
            // Respostas fora da configuração publicada não concluem nem pontuam; ficam preservadas para consulta administrativa.
            if (methodology is null) return ("methodology_unpublished", link.UserId);
            try { ThreeFm.Evaluate(methodology, form, response); }
            catch (ThreeFmAnswerException) { return ("threefm_answers_invalid", link.UserId); }
        }
        return ("associated", link.UserId);
    }

    private static bool SameInitialSubmission(JsonElement response)
    {
        var created = TimestampParts(GoogleTransport.String(response, "createTime"));
        var submitted = TimestampParts(GoogleTransport.String(response, "lastSubmittedTime"));
        if (created.Seconds != submitted.Seconds) return false;
        if (created.Nanoseconds == submitted.Nanoseconds) return true;
        return created.Precision is 0 or 3 && submitted.Precision is 6 or 9 && submitted.Nanoseconds >= created.Nanoseconds &&
            created.Nanoseconds / 1_000_000 == submitted.Nanoseconds / 1_000_000;
    }

    private static (long Seconds, int Nanoseconds, int Precision) TimestampParts(string raw)
    {
        var point = raw.IndexOf('.');
        var precision = 0; var nanoseconds = 0;
        if (point >= 0)
        {
            var end = point + 1;
            while (end < raw.Length && char.IsAsciiDigit(raw[end])) end++;
            precision = end - point - 1;
            if (precision is < 1 or > 9) throw new GoogleIntegrationException("response_invalid");
            nanoseconds = int.Parse(raw[(point + 1)..end].PadRight(9, '0'), System.Globalization.CultureInfo.InvariantCulture);
            raw = raw[..point] + raw[end..];
        }
        if (!DateTimeOffset.TryParse(raw, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var seconds)) throw new GoogleIntegrationException("response_invalid");
        return (seconds.ToUnixTimeSeconds(), nanoseconds, precision);
    }
}

public sealed class GoogleFormsWorker(IServiceScopeFactory scopes, IConfiguration config) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (GoogleIntegration.Enabled(config))
                {
                    using var scope = scopes.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
                    await db.Set<GoogleAttempt>().Where(x => x.ExpiresAt < DateTimeOffset.UtcNow && x.ProtectedData != "")
                        .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ProtectedData, "").SetProperty(x => x.Status, "expired"), stoppingToken);
                    var ids = await db.Set<GoogleFormRegistration>().AsNoTracking().Where(x => x.Status == "active" && x.NextSyncAt <= DateTimeOffset.UtcNow)
                        .OrderBy(x => x.NextSyncAt).Select(x => x.Id).Take(10).ToListAsync(stoppingToken);
                    foreach (var id in ids)
                    {
                        using var syncScope = scopes.CreateScope();
                        await syncScope.ServiceProvider.GetRequiredService<GoogleFormsImporter>().Sync(id, stoppingToken);
                        await Task.Delay(1000, stoppingToken);
                    }
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                // No provider payloads or exception details are logged by the worker.
            }
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
