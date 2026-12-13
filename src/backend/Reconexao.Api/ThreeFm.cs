using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

// Rascunho mutável da configuração de uma inscrição 3FM. Publicar cria ThreeFmVersion imutável.
public sealed class ThreeFmDraft
{
    public Guid RegistrationId { get; set; }
    public required string Definition { get; set; }
    public required string DefinitionHash { get; set; }
    public required string UpdatedBy { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

// Versão publicada: somente inserção (trigger bloqueia UPDATE/DELETE no banco).
public sealed class ThreeFmVersion
{
    public Guid Id { get; set; }
    public Guid RegistrationId { get; set; }
    public int Number { get; set; }
    public required string Definition { get; set; }
    public required string DefinitionHash { get; set; }
    public required string FormSnapshotHash { get; set; }
    public bool Synthetic { get; set; }
    public required string PublishedBy { get; set; }
    public DateTimeOffset PublishedAt { get; set; }
}

// Resultado individual: snapshot do cálculo vinculado à conclusão, revisão e versão usadas. Imutável.
public sealed class ThreeFmResult
{
    public long Id { get; set; }
    public long CompletionId { get; set; }
    public required string UserId { get; set; }
    public required string ActivityId { get; set; }
    public Guid RegistrationId { get; set; }
    public long RevisionId { get; set; }
    public Guid VersionId { get; set; }
    public required string Calculation { get; set; }
    public required string CalculationHash { get; set; }
    public DateTimeOffset CalculatedAt { get; set; }
}

public static class ThreeFm
{
    public const string Kind = "threefm";
    public const int AwardPoints = 10;
    private const int MaxBody = 256 * 1024;
    private static string User(HttpContext c) => c.User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public static void Configure(ModelBuilder model)
    {
        model.Entity<ThreeFmDraft>(e =>
        {
            e.HasKey(x => x.RegistrationId);
            e.Property(x => x.Definition).HasColumnType("text");
            e.Property(x => x.DefinitionHash).HasMaxLength(64);
            e.HasOne<GoogleFormRegistration>().WithOne().HasForeignKey<ThreeFmDraft>(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UpdatedBy).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ThreeFmVersion>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Definition).HasColumnType("text");
            e.Property(x => x.DefinitionHash).HasMaxLength(64);
            e.Property(x => x.FormSnapshotHash).HasMaxLength(64);
            e.HasIndex(x => new { x.RegistrationId, x.Number }).IsUnique();
            e.ToTable(t => t.HasCheckConstraint("CK_ThreeFmVersion_Number", "\"Number\" > 0"));
            e.HasOne<GoogleFormRegistration>().WithMany().HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.PublishedBy).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ThreeFmResult>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Calculation).HasColumnType("text");
            e.Property(x => x.CalculationHash).HasMaxLength(64);
            e.Property(x => x.ActivityId).HasMaxLength(100);
            e.HasIndex(x => x.CompletionId).IsUnique();
            e.HasIndex(x => x.RevisionId).IsUnique();
            e.HasIndex(x => new { x.UserId, x.ActivityId }).IsUnique();
            e.HasIndex(x => new { x.RegistrationId, x.Id });
            e.HasOne<GoogleActivityCompletion>().WithOne().HasForeignKey<ThreeFmResult>(x => x.CompletionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<GoogleFormRegistration>().WithMany().HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<GoogleResponseRevision>().WithMany().HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ThreeFmVersion>().WithMany().HasForeignKey(x => x.VersionId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    public static Task<ThreeFmVersion?> Published(FoundationDbContext db, Guid registrationId, CancellationToken cancellation) =>
        db.Set<ThreeFmVersion>().AsNoTracking().Where(x => x.RegistrationId == registrationId)
            .OrderByDescending(x => x.Number).FirstOrDefaultAsync(cancellation);

    public static bool SyntheticAllowed(IConfiguration config, IHostEnvironment environment) =>
        environment.IsEnvironment("Test") && config.GetValue<bool>("ThreeFm:AllowSyntheticPublication");

    // Valida a submissão contra a versão publicada; não grava nada.
    public static ThreeFmCalculation Evaluate(ThreeFmVersion version, GoogleFormRegistration form, JsonElement response)
    {
        if (version.RegistrationId != form.Id || version.FormSnapshotHash != form.SnapshotHash) throw new ThreeFmAnswerException("version_incompatible");
        var definition = ThreeFmEngine.Parse(version.Definition) ?? throw new ThreeFmAnswerException("version_invalid");
        return ThreeFmEngine.Calculate(definition, ThreeFmEngine.ExtractAnswers(response));
    }

    // Chamado dentro da transação da importação, antes de gravar a conclusão; resultado, conclusão e pontos são atômicos.
    internal static async Task<(ThreeFmVersion Version, ThreeFmCalculation Calculation)> Prepare(FoundationDbContext db, GoogleFormRegistration form, JsonElement? raw, CancellationToken cancellation)
    {
        if (raw is null) throw new GoogleIntegrationException("threefm_response_unavailable");
        var version = await Published(db, form.Id, cancellation) ?? throw new GoogleIntegrationException("methodology_unpublished");
        try { return (version, Evaluate(version, form, raw.Value)); }
        catch (ThreeFmAnswerException) { throw new GoogleIntegrationException("threefm_calculation_failed"); }
    }

    internal static async Task RecordResult(FoundationDbContext db, GoogleFormRegistration form, string userId, GoogleResponseRevision revision,
        ThreeFmVersion version, ThreeFmCalculation calculation, CancellationToken cancellation)
    {
        var completion = await db.Set<GoogleActivityCompletion>().AsNoTracking()
            .SingleAsync(x => x.UserId == userId && x.ActivityId == form.ActivityId && x.RevisionId == revision.Id, cancellation);
        var json = JsonSerializer.Serialize(calculation, ThreeFmEngine.Json);
        db.Add(new ThreeFmResult
        {
            CompletionId = completion.Id, UserId = userId, ActivityId = form.ActivityId, RegistrationId = form.Id, RevisionId = revision.Id,
            VersionId = version.Id, Calculation = json, CalculationHash = ThreeFmEngine.Hash(json), CalculatedAt = completion.AcceptedAt,
        });
        await db.SaveChangesAsync(cancellation);
        GoogleIntegration.Audit(db, "threefm_result_recorded", userId);
    }

    public static void MapThreeFm(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin/3fm").RequireAuthorization(p => p.RequireRole("admin"))
            .WithMetadata(new RequestSizeLimitAttribute(MaxBody)).AddEndpointFilter(async (context, next) =>
            {
                var http = context.HttpContext;
                if (http.Request.ContentLength > MaxBody) return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
                if (!HttpMethods.IsGet(http.Request.Method))
                {
                    try { await http.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(http); }
                    catch (AntiforgeryValidationException) { return Results.Problem(statusCode: 400, title: "Requisição inválida. Atualize a página."); }
                }
                return await next(context);
            });
        admin.MapGet("/forms", Forms);
        admin.MapGet("/forms/{id:guid}", Form);
        admin.MapPost("/forms/{id:guid}/draft", SaveDraft);
        admin.MapPost("/forms/{id:guid}/draft/discard", DiscardDraft);
        admin.MapPost("/forms/{id:guid}/draft/validate", ValidateDraft);
        admin.MapPost("/forms/{id:guid}/draft/simulate", SimulateDraft);
        admin.MapPost("/forms/{id:guid}/publish", Publish);
        admin.MapGet("/versions/{id:guid}", Version);
        admin.MapPost("/versions/{id:guid}/simulate", SimulateVersion);
        admin.MapGet("/results", Results_);
        admin.MapGet("/results/{id:long}", Result);
        app.MapGet("/api/student/3fm", Student).RequireAuthorization(p => p.RequireRole("aluno"));
    }

    private static Task<GoogleFormRegistration?> Registration(FoundationDbContext db, Guid id, CancellationToken cancellation) =>
        db.Set<GoogleFormRegistration>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Kind == Kind, cancellation);

    private static Task<GoogleFormRegistration?> LockRegistration(FoundationDbContext db, Guid id, CancellationToken cancellation) =>
        db.Set<GoogleFormRegistration>().FromSqlInterpolated($"SELECT * FROM \"GoogleFormRegistration\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellation);

    private static object Issues(IEnumerable<ThreeFmIssue> issues) => issues.Select(x => new { x.Code, x.Detail }).ToArray();

    private static async Task<IResult> Forms(FoundationDbContext db, CancellationToken cancellation)
    {
        var forms = await db.Set<GoogleFormRegistration>().AsNoTracking().Where(x => x.Kind == Kind).OrderBy(x => x.Version).ToListAsync(cancellation);
        var ids = forms.Select(x => x.Id).ToArray();
        var versions = await db.Set<ThreeFmVersion>().AsNoTracking().Where(x => ids.Contains(x.RegistrationId))
            .Select(x => new { x.RegistrationId, x.Number, x.PublishedAt, x.Synthetic }).ToListAsync(cancellation);
        var drafts = await db.Set<ThreeFmDraft>().AsNoTracking().Where(x => ids.Contains(x.RegistrationId)).Select(x => x.RegistrationId).ToListAsync(cancellation);
        var results = await db.Set<ThreeFmResult>().AsNoTracking().Where(x => ids.Contains(x.RegistrationId)).GroupBy(x => x.RegistrationId)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, cancellation);
        return Results.Ok(new
        {
            items = forms.Select(form =>
            {
                var instrument = ThreeFmEngine.ReadInstrument(form.Snapshot);
                var latest = versions.Where(v => v.RegistrationId == form.Id).OrderByDescending(v => v.Number).FirstOrDefault();
                return new
                {
                    form.Id, form.FormId, form.ActivityId, registrationVersion = form.Version, form.Status, title = instrument.Title,
                    questionCount = instrument.Questions.Count, supported = ThreeFmEngine.InstrumentSupported(instrument),
                    published = latest is null ? null : new { latest.Number, latest.PublishedAt, latest.Synthetic },
                    versionCount = versions.Count(v => v.RegistrationId == form.Id), hasDraft = drafts.Contains(form.Id),
                    resultCount = results.GetValueOrDefault(form.Id),
                };
            }),
            approvedBands = ThreeFmEngine.ApprovedBands,
            pillars = ThreeFmEngine.Pillars.Select(p => new { p.Key, p.Name }),
            questionCount = ThreeFmEngine.QuestionCount, dimensionCount = ThreeFmEngine.DimensionCount,
        });
    }

    private static async Task<IResult> Form(Guid id, FoundationDbContext db, IConfiguration config, IHostEnvironment environment, CancellationToken cancellation)
    {
        var form = await Registration(db, id, cancellation);
        if (form is null) return Results.NotFound();
        var instrument = ThreeFmEngine.ReadInstrument(form.Snapshot);
        var draft = await db.Set<ThreeFmDraft>().AsNoTracking().SingleOrDefaultAsync(x => x.RegistrationId == id, cancellation);
        var versions = await db.Set<ThreeFmVersion>().AsNoTracking().Where(x => x.RegistrationId == id).OrderByDescending(x => x.Number).ToListAsync(cancellation);
        var people = versions.Select(x => x.PublishedBy).Append(draft?.UpdatedBy ?? "").Distinct().ToArray();
        var emails = await db.Users.AsNoTracking().Where(x => people.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Email, cancellation);
        return Results.Ok(new
        {
            form.Id, form.FormId, form.ActivityId, registrationVersion = form.Version, form.Status, title = instrument.Title,
            supported = ThreeFmEngine.InstrumentSupported(instrument),
            questions = instrument.Questions.Select(q => new { q.QuestionId, q.Title, q.Options }),
            draft = draft is null ? null : new
            {
                definition = JsonSerializer.Deserialize<JsonElement>(draft.Definition), hash = draft.DefinitionHash, draft.UpdatedAt,
                updatedBy = emails.GetValueOrDefault(draft.UpdatedBy),
            },
            versions = versions.Select(v => new { v.Id, v.Number, v.PublishedAt, publishedBy = emails.GetValueOrDefault(v.PublishedBy), v.Synthetic, v.DefinitionHash }),
            syntheticPublicationAllowed = SyntheticAllowed(config, environment),
        });
    }

    public sealed record DraftInput(JsonElement Definition);
    private static async Task<IResult> SaveDraft(Guid id, DraftInput input, HttpContext c, FoundationDbContext db, CancellationToken cancellation)
    {
        if (input.Definition.ValueKind != JsonValueKind.Object) return Results.BadRequest(new { status = "definition_invalid" });
        var raw = input.Definition.GetRawText();
        var definition = ThreeFmEngine.Parse(raw);
        if (definition is null) return Results.BadRequest(new { status = "definition_invalid" });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var form = await LockRegistration(db, id, cancellation);
        if (form is null || form.Kind != Kind) return Results.NotFound();
        var draft = await db.Set<ThreeFmDraft>().SingleOrDefaultAsync(x => x.RegistrationId == id, cancellation);
        var normalized = JsonSerializer.Serialize(definition, ThreeFmEngine.Json);
        var hash = ThreeFmEngine.Hash(normalized);
        if (draft is null) db.Add(draft = new ThreeFmDraft { RegistrationId = id, Definition = normalized, DefinitionHash = hash, UpdatedBy = User(c), UpdatedAt = DateTimeOffset.UtcNow });
        else { draft.Definition = normalized; draft.DefinitionHash = hash; draft.UpdatedBy = User(c); draft.UpdatedAt = DateTimeOffset.UtcNow; }
        GoogleIntegration.Audit(db, "threefm_draft_saved", User(c));
        await db.SaveChangesAsync(cancellation); await transaction.CommitAsync(cancellation);
        var issues = ThreeFmEngine.Validate(definition, ThreeFmEngine.ReadInstrument(form.Snapshot));
        return Results.Ok(new { hash, draft.UpdatedAt, issues = Issues(issues) });
    }

    private static async Task<IResult> DiscardDraft(Guid id, HttpContext c, FoundationDbContext db, CancellationToken cancellation)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var form = await LockRegistration(db, id, cancellation);
        if (form is null || form.Kind != Kind) return Results.NotFound();
        await db.Set<ThreeFmDraft>().Where(x => x.RegistrationId == id).ExecuteDeleteAsync(cancellation);
        GoogleIntegration.Audit(db, "threefm_draft_discarded", User(c));
        await db.SaveChangesAsync(cancellation); await transaction.CommitAsync(cancellation);
        return Results.NoContent();
    }

    private static async Task<(GoogleFormRegistration? Form, ThreeFmDraft? Draft, ThreeFmDefinition? Definition, IReadOnlyList<ThreeFmIssue> Issues)> LoadDraft(
        FoundationDbContext db, Guid id, CancellationToken cancellation)
    {
        var form = await Registration(db, id, cancellation);
        if (form is null) return (null, null, null, []);
        var draft = await db.Set<ThreeFmDraft>().AsNoTracking().SingleOrDefaultAsync(x => x.RegistrationId == id, cancellation);
        var definition = draft is null ? null : ThreeFmEngine.Parse(draft.Definition);
        return (form, draft, definition, ThreeFmEngine.Validate(definition, ThreeFmEngine.ReadInstrument(form.Snapshot)));
    }

    private static async Task<IResult> ValidateDraft(Guid id, FoundationDbContext db, CancellationToken cancellation)
    {
        var (form, draft, _, issues) = await LoadDraft(db, id, cancellation);
        if (form is null) return Results.NotFound();
        return Results.Ok(new { valid = issues.Count == 0, hash = draft?.DefinitionHash, issues = Issues(issues) });
    }

    public sealed record SimulateInput(Dictionary<string, string>? Answers);
    private static IResult Simulate(ThreeFmDefinition definition, SimulateInput input)
    {
        if (input.Answers is null || input.Answers.Count > 200) return Results.BadRequest(new { status = "answers_invalid" });
        try { return Results.Ok(new { calculation = Present(ThreeFmEngine.Calculate(definition, input.Answers), true) }); }
        catch (ThreeFmAnswerException exception) { return Results.UnprocessableEntity(new { status = exception.Code, detail = exception.Detail }); }
    }

    private static async Task<IResult> SimulateDraft(Guid id, SimulateInput input, FoundationDbContext db, CancellationToken cancellation)
    {
        var (form, _, definition, issues) = await LoadDraft(db, id, cancellation);
        if (form is null) return Results.NotFound();
        if (definition is null || issues.Count > 0) return Results.Conflict(new { status = "configuration_invalid", issues = Issues(issues) });
        return Simulate(definition, input);
    }

    private static async Task<IResult> SimulateVersion(Guid id, SimulateInput input, FoundationDbContext db, CancellationToken cancellation)
    {
        var version = await db.Set<ThreeFmVersion>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellation);
        var definition = version is null ? null : ThreeFmEngine.Parse(version.Definition);
        return definition is null ? Results.NotFound() : Simulate(definition, input);
    }

    public sealed record PublishInput(string? DraftHash, bool ConfirmPublication);
    private static async Task<IResult> Publish(Guid id, PublishInput input, HttpContext c, FoundationDbContext db, IConfiguration config, IHostEnvironment environment, CancellationToken cancellation)
    {
        if (!input.ConfirmPublication || string.IsNullOrWhiteSpace(input.DraftHash)) return Results.BadRequest(new { status = "publication_confirmation_required" });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var form = await LockRegistration(db, id, cancellation);
        if (form is null || form.Kind != Kind) return Results.NotFound();
        if (form.Status != "active") return Results.Conflict(new { status = "form_not_active" });
        var draft = await db.Set<ThreeFmDraft>().SingleOrDefaultAsync(x => x.RegistrationId == id, cancellation);
        if (draft is null || draft.DefinitionHash != input.DraftHash) return Results.Conflict(new { status = "draft_changed" });
        var definition = ThreeFmEngine.Parse(draft.Definition);
        var issues = ThreeFmEngine.Validate(definition, ThreeFmEngine.ReadInstrument(form.Snapshot));
        if (definition is null || issues.Count > 0) return Results.Conflict(new { status = "configuration_invalid", issues = Issues(issues) });
        if (definition.Synthetic && !SyntheticAllowed(config, environment)) return Results.Conflict(new { status = "synthetic_not_publishable" });
        var canonical = ThreeFmEngine.Canonical(definition);
        var number = (await db.Set<ThreeFmVersion>().Where(x => x.RegistrationId == id).MaxAsync(x => (int?)x.Number, cancellation) ?? 0) + 1;
        var version = new ThreeFmVersion
        {
            Id = Guid.NewGuid(), RegistrationId = id, Number = number, Definition = canonical, DefinitionHash = ThreeFmEngine.Hash(canonical),
            FormSnapshotHash = form.SnapshotHash, Synthetic = definition.Synthetic, PublishedBy = User(c), PublishedAt = DateTimeOffset.UtcNow,
        };
        db.Add(version); db.Remove(draft);
        GoogleIntegration.Audit(db, definition.Synthetic ? "threefm_synthetic_version_published" : "threefm_version_published", User(c));
        await db.SaveChangesAsync(cancellation); await transaction.CommitAsync(cancellation);
        return Results.Created($"/api/admin/3fm/versions/{version.Id}", new { version.Id, version.Number, version.DefinitionHash, version.Synthetic });
    }

    private static async Task<IResult> Version(Guid id, FoundationDbContext db, CancellationToken cancellation)
    {
        var version = await db.Set<ThreeFmVersion>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellation);
        if (version is null) return Results.NotFound();
        return Results.Ok(new { version.Id, version.RegistrationId, version.Number, version.PublishedAt, version.Synthetic, version.DefinitionHash,
            definition = JsonSerializer.Deserialize<JsonElement>(version.Definition) });
    }

    private static async Task<IResult> Results_(HttpContext c, FoundationDbContext db, CancellationToken cancellation)
    {
        var limit = int.TryParse(c.Request.Query["limit"], out var requested) ? Math.Clamp(requested, 1, 50) : 20;
        var after = long.TryParse(c.Request.Query["after"], out var cursor) ? cursor : 0;
        var query = db.Set<ThreeFmResult>().AsNoTracking().Where(x => x.Id > after);
        if (Guid.TryParse(c.Request.Query["registrationId"], out var registration)) query = query.Where(x => x.RegistrationId == registration);
        var rows = await query.OrderBy(x => x.Id).Take(limit + 1)
            .Join(db.Set<ThreeFmVersion>(), r => r.VersionId, v => v.Id, (r, v) => new { r.Id, r.UserId, r.RegistrationId, r.CalculatedAt, r.Calculation, v.Number, v.Synthetic })
            .ToListAsync(cancellation);
        var users = rows.Select(x => x.UserId).Distinct().ToArray();
        var emails = await db.Users.AsNoTracking().Where(x => users.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Email, cancellation);
        var items = rows.Take(limit).Select(x =>
        {
            var calculation = JsonSerializer.Deserialize<ThreeFmCalculation>(x.Calculation, ThreeFmEngine.Json)!;
            return new
            {
                id = x.Id.ToString(CultureInfo.InvariantCulture), student = emails.GetValueOrDefault(x.UserId), x.RegistrationId, x.CalculatedAt,
                versionNumber = x.Number, x.Synthetic,
                pillars = calculation.Pillars.Select(p => new { p.Key, p.Name, display = Display(p.Display), p.Band }),
            };
        }).ToArray();
        return Results.Ok(new { items, nextCursor = rows.Count > limit ? items.Last().id : null });
    }

    private static async Task<IResult> Result(long id, FoundationDbContext db, CancellationToken cancellation)
    {
        var result = await db.Set<ThreeFmResult>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellation);
        if (result is null) return Results.NotFound();
        var version = await db.Set<ThreeFmVersion>().AsNoTracking().SingleAsync(x => x.Id == result.VersionId, cancellation);
        var completion = await db.Set<GoogleActivityCompletion>().AsNoTracking().SingleAsync(x => x.Id == result.CompletionId, cancellation);
        var email = await db.Users.AsNoTracking().Where(x => x.Id == result.UserId).Select(x => x.Email).SingleOrDefaultAsync(cancellation);
        var points = await db.Set<PointAward>().AsNoTracking().AnyAsync(x => x.CompletionId == result.CompletionId, cancellation);
        var calculation = JsonSerializer.Deserialize<ThreeFmCalculation>(result.Calculation, ThreeFmEngine.Json)!;
        return Results.Ok(new
        {
            id = result.Id.ToString(CultureInfo.InvariantCulture), student = email, result.RegistrationId, revisionId = result.RevisionId.ToString(CultureInfo.InvariantCulture),
            completion.SubmittedAt, result.CalculatedAt, versionId = version.Id, versionNumber = version.Number, version.Synthetic, version.DefinitionHash,
            result.CalculationHash, integrity = ThreeFmEngine.Hash(result.Calculation) == result.CalculationHash, pointsAwarded = points ? AwardPoints : 0,
            calculation = Present(calculation, true),
        });
    }

    private static string Display(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);

    private static object Present(ThreeFmCalculation calculation, bool exact)
    {
        object Score(ThreeFmScore s) => exact
            ? new { s.Key, s.Name, s.QuestionCount, numerator = s.Numerator.ToString(CultureInfo.InvariantCulture), denominator = s.Denominator.ToString(CultureInfo.InvariantCulture),
                display = Display(s.Display), s.Band, s.BandIndex, s.Text, s.RoundedAtBoundary }
            : new { s.Key, s.Name, display = Display(s.Display), s.Band, s.BandIndex, s.Text, s.RoundedAtBoundary };
        return new
        {
            dimensions = calculation.Dimensions.Select(Score), pillars = calculation.Pillars.Select(Score),
            highlights = new { pillars = calculation.PillarHighlights, dimensions = calculation.DimensionHighlights },
            opportunities = new { pillars = calculation.PillarOpportunities, dimensions = calculation.DimensionOpportunities },
        };
    }

    // Somente a devolutiva do próprio aluno; nunca respostas brutas, numeradores de terceiros ou dados de outros alunos.
    private static async Task<IResult> Student(HttpContext c, FoundationDbContext db, IConfiguration config, TimeProvider clock, CancellationToken cancellation)
    {
        var userId = User(c);
        var result = await db.Set<ThreeFmResult>().AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.Id).FirstOrDefaultAsync(cancellation);
        if (result is not null)
        {
            var version = await db.Set<ThreeFmVersion>().AsNoTracking().SingleAsync(x => x.Id == result.VersionId, cancellation);
            var registration = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleAsync(x => x.Id == result.RegistrationId, cancellation);
            var completion = await db.Set<GoogleActivityCompletion>().AsNoTracking().SingleAsync(x => x.Id == result.CompletionId && x.UserId == userId, cancellation);
            var points = await db.Set<PointAward>().AsNoTracking().AnyAsync(x => x.CompletionId == result.CompletionId && x.UserId == userId, cancellation);
            var calculation = JsonSerializer.Deserialize<ThreeFmCalculation>(result.Calculation, ThreeFmEngine.Json)!;
            return Results.Ok(new
            {
                status = "completed", title = ThreeFmEngine.ReadInstrument(registration.Snapshot).Title, versionNumber = version.Number,
                completedAt = completion.SubmittedAt, pointsAwarded = points ? AwardPoints : 0, result = Present(calculation, false),
            });
        }
        var forms = await db.Set<GoogleFormRegistration>().AsNoTracking().Where(x => x.Kind == Kind && x.Status == "active").ToListAsync(cancellation);
        var latest = forms.OrderByDescending(x => x.Version).FirstOrDefault();
        if (latest is null) return Results.Ok(new { status = "not_configured" });
        if (await Published(db, latest.Id, cancellation) is null) return Results.Ok(new { status = "unavailable" });
        var completed = await db.Set<GoogleActivityCompletion>().AsNoTracking().AnyAsync(x => x.UserId == userId && x.Kind == Kind, cancellation);
        if (completed) return Results.Ok(new { status = "processing" });
        var linked = await db.Set<GoogleIdentityLink>().AsNoTracking().AnyAsync(x => x.UserId == userId, cancellation);
        var access = await LearningAccess.ActiveGrants(db, userId, clock.GetUtcNow()).AnyAsync(cancellation);
        var reason = !GoogleIntegration.Enabled(config) ? "google_disabled" : !access ? "access_required" : !linked ? "google_link_required"
            : EntryPolicy.FormUrl(latest.Snapshot) is null ? "form_unavailable" : null;
        return Results.Ok(new { status = "pending", registrationId = latest.Id, available = reason is null, reason });
    }
}
