using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public static class NativeForms
{
    private static readonly TimeZoneInfo Brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    public sealed record RevisionInput(int Revision);
    private static string User(HttpContext c) => c.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private static IDataProtector Protector(IDataProtectionProvider p) => p.CreateProtector("Reconexao.NativeForms.v1");
    private static object Detail(NativeFormVersion f) => new { f.Id, f.ActivityId, f.Kind, f.Version, f.Revision, f.Status, f.DayDate, f.ModuleId, f.LessonId, f.OpensAt, f.ClosesAt, content = NativeFormsModel.Content(f) };
    private static NativeFormInput Input(NativeFormVersion f) => new(f.ActivityId, f.Kind, NativeFormsModel.Content(f), f.Revision, f.DayDate, f.ModuleId, f.LessonId, f.OpensAt, f.ClosesAt);
    private static void Audit(FoundationDbContext db, NativeFormVersion form, string actor, string action, DateTimeOffset now) => db.Add(new NativeFormAudit { FormVersionId = form.Id, ActorId = actor, Action = action, CreatedAt = now });
    private static Task Lock(FoundationDbContext db, CancellationToken ct) => db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504003)", ct);
    public static void MapNativeForms(this WebApplication app)
    {
        var all = app.MapGroup("/api").AddEndpointFilter(async (ctx, next) =>
        {
            if (!ctx.HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue("NativeForms:Enabled", true)) return Results.Json(new { status = "native_forms_disabled" }, statusCode: 503);
            if (ctx.HttpContext.Request.ContentLength > 512 * 1024) return Results.BadRequest(new { status = "body_too_large" });
            return await next(ctx);
        });
        var admin = all.MapGroup("/admin/native-forms").RequireAuthorization(p => p.RequireRole("admin")).AddEndpointFilter(LearningAccess.VerifyCsrf);
        admin.MapGet("", async (FoundationDbContext db, int? page, CancellationToken ct) =>
        {
            var index = Math.Clamp(page ?? 0, 0, 100000);
            var rows = await db.Set<NativeFormVersion>().AsNoTracking().OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Skip(index * 50).Take(51).ToListAsync(ct);
            return Results.Ok(new { items = rows.Take(50).Select(Detail), hasMore = rows.Count > 50 });
        });
        admin.MapGet("/{id:guid}", async (Guid id, FoundationDbContext db, CancellationToken ct) =>
        {
            var form = await db.Set<NativeFormVersion>().AsNoTracking().SingleOrDefaultAsync(f => f.Id == id, ct);
            return form is null ? Results.NotFound() : Results.Ok(Detail(form));
        });
        admin.MapPost("", Create);
        admin.MapPost("/{id:guid}/save", Save);
        foreach (var action in new[] { "publish", "archive", "duplicate", "new-version", "delete" })
        {
            var captured = action;
            admin.MapPost("/{id:guid}/" + action, (Guid id, RevisionInput input, HttpContext c, FoundationDbContext db, TimeProvider clock, IHostEnvironment env, IConfiguration config) => Lifecycle(id, input, captured, c, db, clock, env, config));
        }
        admin.MapPost("/{id:guid}/simulate", async (Guid id, NativeAnswerInput input, FoundationDbContext db, CancellationToken ct) =>
        {
            var form = await db.Set<NativeFormVersion>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
            if (form is null) return Results.NotFound();
            if (form.Revision != input.Revision) return Results.Conflict(new { status = "revision_conflict" });
            var content = NativeFormsModel.Content(form);
            var errors = NativeFormsValidation.Validate(Input(form), true).Concat(NativeFormsValidation.Answers(content, input.Answers, true)).ToArray();
            return errors.Length > 0 ? Results.BadRequest(new { errors }) : Results.Ok(new { valid = true, result = form.Kind == "threefm" ? NativeFormsValidation.Calculate(content, input.Answers) : null });
        });
        admin.MapGet("/{id:guid}/responses", Responses);
        admin.MapGet("/{id:guid}/export", Export);
        var student = all.MapGroup("/student/native-forms").RequireAuthorization(p => p.RequireRole("aluno")).WithMetadata(BeforeInitialAllowed.Instance).AddEndpointFilter(LearningAccess.VerifyCsrf);
        student.MapGet("", ListStudent);
        student.MapGet("/results", ResultsStudent);
        student.MapGet("/{id:guid}", ReadStudent);
        student.MapPost("/{id:guid}/draft", (Guid id, NativeAnswerInput input, HttpContext c, FoundationDbContext db, TimeProvider clock, IDataProtectionProvider protection) => Answer(id, input, false, c, db, clock, protection));
        student.MapPost("/{id:guid}/submit", (Guid id, NativeAnswerInput input, HttpContext c, FoundationDbContext db, TimeProvider clock, IDataProtectionProvider protection) => Answer(id, input, true, c, db, clock, protection));
    }
    private static async Task<bool> PlacementValid(FoundationDbContext db, NativeFormInput input, CancellationToken ct) =>
        (!input.ModuleId.HasValue || await db.Set<CourseModule>().AnyAsync(x => x.Id == input.ModuleId, ct)) &&
        (!input.LessonId.HasValue || await db.Set<CourseLesson>().AnyAsync(x => x.Id == input.LessonId, ct));
    private static async Task<IResult> Create(NativeFormInput input, HttpContext c, FoundationDbContext db, TimeProvider clock)
    {
        input = input with { OpensAt = input.OpensAt?.ToUniversalTime(), ClosesAt = input.ClosesAt?.ToUniversalTime() };
        var errors = NativeFormsValidation.Validate(input, false);
        if (errors.Count > 0) return Results.BadRequest(new { errors });
        var ct = c.RequestAborted;
        if (!await PlacementValid(db, input, ct)) return Results.BadRequest(new { errors = new[] { "placement_invalid" } });
        await using var transaction = await db.Database.BeginTransactionAsync(ct); await Lock(db, ct);
        var definition = await db.Set<ActivityDefinition>().SingleOrDefaultAsync(x => x.ActivityId == input.ActivityId, ct);
        if (definition is not null && definition.Kind != input.Kind || input.Kind == "initial" && await db.Set<ActivityDefinition>().AnyAsync(x => x.Kind == "initial" && x.ActivityId != input.ActivityId, ct)) return Results.Conflict(new { status = "activity_kind_conflict" });
        if (definition is null) db.Add(new ActivityDefinition { ActivityId = input.ActivityId, Kind = input.Kind });
        if (await db.Set<NativeFormVersion>().AnyAsync(x => x.ActivityId == input.ActivityId && x.Status == "draft", ct)) return Results.Conflict(new { status = "draft_exists" });
        var version = (await db.Set<NativeFormVersion>().Where(x => x.ActivityId == input.ActivityId).MaxAsync(x => (int?)x.Version, ct) ?? 0) + 1;
        var form = new NativeFormVersion { Id = Guid.NewGuid(), ActivityId = input.ActivityId, Kind = input.Kind, Version = version, Revision = 1, Status = "draft", Content = JsonSerializer.Serialize(input.Content, NativeFormsModel.Json), DayDate = input.DayDate, ModuleId = input.ModuleId, LessonId = input.LessonId, OpensAt = input.OpensAt, ClosesAt = input.ClosesAt, CreatedBy = User(c), CreatedAt = clock.GetUtcNow() };
        db.Add(form); Audit(db, form, User(c), "created", clock.GetUtcNow()); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
        return Results.Created($"/api/admin/native-forms/{form.Id}", Detail(form));
    }
    private static async Task<IResult> Save(Guid id, NativeFormInput input, HttpContext c, FoundationDbContext db, TimeProvider clock)
    {
        var errors = NativeFormsValidation.Validate(input, false);
        if (errors.Count > 0) return Results.BadRequest(new { errors });
        var ct = c.RequestAborted;
        if (!await PlacementValid(db, input, ct)) return Results.BadRequest(new { errors = new[] { "placement_invalid" } });
        await using var transaction = await db.Database.BeginTransactionAsync(ct); await Lock(db, ct);
        var form = await db.Set<NativeFormVersion>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (form is null) return Results.NotFound();
        if (form.Status != "draft" || form.Revision != input.Revision || form.ActivityId != input.ActivityId || form.Kind != input.Kind) return Results.Conflict(new { status = "immutable_or_revision_conflict" });
        form.Content = JsonSerializer.Serialize(input.Content, NativeFormsModel.Json); form.DayDate = input.DayDate; form.ModuleId = input.ModuleId; form.LessonId = input.LessonId; form.OpensAt = input.OpensAt?.ToUniversalTime(); form.ClosesAt = input.ClosesAt?.ToUniversalTime(); form.Revision++;
        Audit(db, form, User(c), "saved", clock.GetUtcNow()); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return Results.Ok(Detail(form));
    }
    private static async Task<IResult> Lifecycle(Guid id, RevisionInput input, string action, HttpContext c, FoundationDbContext db, TimeProvider clock, IHostEnvironment env, IConfiguration config)
    {
        var ct = c.RequestAborted; await using var transaction = await db.Database.BeginTransactionAsync(ct); await Lock(db, ct);
        var form = await db.Set<NativeFormVersion>().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (form is null) return Results.NotFound();
        if (form.Revision != input.Revision) return Results.Conflict(new { status = "revision_conflict" });
        if (action == "publish")
        {
            if (form.Status != "draft") return Results.Conflict(new { status = "immutable_version" });
            var errors = NativeFormsValidation.Validate(Input(form), true).ToList();
            if (NativeFormsModel.Content(form).Synthetic && !(env.IsEnvironment("Test") && config.GetValue<bool>("NativeForms:AllowSyntheticPublication"))) errors.Add("synthetic_publication_forbidden");
            if (errors.Count > 0) return Results.BadRequest(new { errors });
            form.Status = "published"; form.Revision++;
        }
        else if (action == "archive")
        {
            if (form.Status != "published") return Results.Conflict(new { status = "published_required" });
            form.Status = "archived"; form.Revision++;
        }
        else if (action == "delete")
        {
            if (form.Status != "draft" || await db.Set<NativeSubmission>().AnyAsync(x => x.FormVersionId == id, ct)) return Results.Conflict(new { status = "history_protected" });
            await db.Set<NativeFormAudit>().Where(x => x.FormVersionId == id).ExecuteDeleteAsync(ct);
            ActivityData.Audit(db, "native_draft_deleted", User(c));
            db.Remove(form); await db.SaveChangesAsync(ct);
            if (!await db.Set<NativeFormVersion>().AnyAsync(x => x.ActivityId == form.ActivityId, ct) &&
                !await db.Set<LegacyFormVersion>().AnyAsync(x => x.ActivityId == form.ActivityId, ct) &&
                !await db.Set<ActivityCompletion>().AnyAsync(x => x.ActivityId == form.ActivityId, ct))
                await db.Set<ActivityDefinition>().Where(x => x.ActivityId == form.ActivityId).ExecuteDeleteAsync(ct);
            await transaction.CommitAsync(ct); return Results.NoContent();
        }
        else
        {
            var activity = form.ActivityId;
            if (action == "duplicate")
            {
                if (form.Kind == "initial") return Results.Conflict(new { status = "initial_unique_use_new_version" });
                activity = form.ActivityId[..Math.Min(form.ActivityId.Length, 60)] + "-copy-" + Guid.NewGuid().ToString("N");
                db.Add(new ActivityDefinition { ActivityId = activity, Kind = form.Kind });
            }
            else if (form.Status == "draft") return Results.Conflict(new { status = "published_required" });
            if (await db.Set<NativeFormVersion>().AnyAsync(x => x.ActivityId == activity && x.Status == "draft", ct)) return Results.Conflict(new { status = "draft_exists" });
            var next = (await db.Set<NativeFormVersion>().Where(x => x.ActivityId == activity).MaxAsync(x => (int?)x.Version, ct) ?? 0) + 1;
            var clone = new NativeFormVersion { Id = Guid.NewGuid(), ActivityId = activity, Kind = form.Kind, Version = next, Revision = 1, Status = "draft", Content = form.Content, DayDate = form.DayDate, ModuleId = form.ModuleId, LessonId = form.LessonId, OpensAt = form.OpensAt, ClosesAt = form.ClosesAt, CreatedAt = clock.GetUtcNow(), CreatedBy = User(c) };
            db.Add(clone); Audit(db, clone, User(c), action, clock.GetUtcNow()); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return Results.Ok(Detail(clone));
        }
        Audit(db, form, User(c), action, clock.GetUtcNow()); await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct); return Results.Ok(Detail(form));
    }
    private static async Task<string?> Eligibility(FoundationDbContext db, NativeFormVersion form, string user, DateTimeOffset now, bool pinned, CancellationToken ct)
    {
        if (form.Kind != "initial" && !await EntryPolicy.HasInitial(db, user, ct)) return "initial_required";
        if (form.Status != "published") return "form_unavailable";
        if (!pinned && await db.Set<NativeFormVersion>().AnyAsync(x => x.ActivityId == form.ActivityId && x.Status == "published" && x.Version > form.Version, ct)) return "version_unavailable";
        if (form.OpensAt > now || form.ClosesAt <= now) return "outside_window";
        if (form.Kind == "day" && form.DayDate != DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Brasilia).DateTime)) return "outside_day";
        if (form.Kind == "followup")
        {
            var initial = await db.Set<ActivityCompletion>().AsNoTracking().SingleAsync(x => x.UserId == user && x.Kind == "initial", ct);
            var due = EntryPolicy.FollowUpAvailableAt(initial.SubmittedAt);
            if (due is null || now < due) return "followup_not_available";
        }
        if (form.Kind is "common" or "threefm")
        {
            var level = await LearningAccess.HighestLevel(db, user, now, ct);
            if (level == 0) return "access_required";
            if (form.ModuleId.HasValue && !await db.Set<CourseModule>().AnyAsync(x => x.Id == form.ModuleId && x.Published && x.Level <= level, ct)) return "catalog_unavailable";
            if (form.LessonId.HasValue && !await db.Set<CourseLesson>().AnyAsync(x => x.Id == form.LessonId && x.Published && !x.Archived && x.Module.Published && x.Module.Level <= level, ct)) return "catalog_unavailable";
        }
        if (await db.Set<ActivityCompletion>().AnyAsync(x => x.UserId == user && x.ActivityId == form.ActivityId, ct)) return "activity_completed";
        if (form.Kind == "day")
        {
            var key = form.DayDate!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (await db.Set<PointAward>().AnyAsync(x => x.UserId == user && x.Kind == "day" && x.EventKey == key, ct)) return "day_completed";
        }
        return null;
    }
    private static async Task<IResult> ListStudent(HttpContext c, FoundationDbContext db, TimeProvider clock, int? page)
    {
        var user = User(c); var ct = c.RequestAborted; var initial = await EntryPolicy.HasInitial(db, user, ct);
        var index = Math.Clamp(page ?? 0, 0, 100000);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Brasilia).DateTime);
        var rows = await db.Set<NativeFormVersion>().AsNoTracking().Where(x => x.Status == "published" && (initial || x.Kind == "initial") && (x.Kind != "day" || x.DayDate == today) &&
            (!db.Set<NativeFormVersion>().Any(y => y.ActivityId == x.ActivityId && y.Status == "published" && y.Version > x.Version) || db.Set<NativeSubmission>().Any(s => s.UserId == user && s.FormVersionId == x.Id && s.SubmittedAt == null)))
            .OrderBy(x => x.ActivityId).ThenByDescending(x => x.Version).Skip(index * 50).Take(51).ToListAsync(ct);
        var items = new List<object>();
        foreach (var f in rows.Take(50))
        {
            var pinned = await db.Set<NativeSubmission>().AnyAsync(x => x.UserId == user && x.FormVersionId == f.Id, ct);
            var reason = await Eligibility(db, f, user, clock.GetUtcNow(), pinned, ct);
            // Exercícios/3FM fora do nível ou da vigência do aluno ficam ocultos, como no catálogo.
            if (reason is "catalog_unavailable" or "access_required") continue;
            items.Add(new { f.Id, f.ActivityId, f.Kind, f.Version, f.Status, f.Revision, title = NativeFormsModel.Content(f).Title, f.DayDate, available = reason is null, reason, completed = reason is "activity_completed" or "day_completed" });
        }
        return Results.Ok(new { items, hasMore = rows.Count > 50 });
    }
    private static async Task<IResult> ReadStudent(Guid id, HttpContext c, FoundationDbContext db, TimeProvider clock, IDataProtectionProvider protection)
    {
        var user = User(c); var ct = c.RequestAborted;
        var form = await db.Set<NativeFormVersion>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (form is null) return Results.NotFound();
        var submission = await db.Set<NativeSubmission>().AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user && x.FormVersionId == id, ct);
        if (form.Kind != "initial" && !await EntryPolicy.HasInitial(db, user, ct)) return Results.Json(new { status = "initial_required" }, statusCode: 403);
        var completed = await db.Set<ActivityCompletion>().AnyAsync(x => x.UserId == user && x.ActivityId == form.ActivityId, ct);
        if (completed && form.Status == "draft") return Results.NotFound();
        if (completed) return Results.Ok(new { form.Id, form.ActivityId, form.Kind, form.Version, form.Status, form.Revision, form.DayDate, title = NativeFormsModel.Content(form).Title, completed = true, answers = new Dictionary<string, string[]>(), attemptRevision = submission?.Revision ?? 0, result = submission?.ProtectedResult is null ? (JsonElement?)null : JsonSerializer.Deserialize<JsonElement>(Protector(protection).Unprotect(submission.ProtectedResult)) });
        var reason = await Eligibility(db, form, user, clock.GetUtcNow(), submission is not null, ct);
        if (reason is not null) return Results.Json(new { status = reason }, statusCode: 403);
        var content = NativeFormsModel.Content(form);
        var safeContent = content with { Questions = content.Questions.Select(q => q with { Weight = 1, Reverse = false, Dimension = null, Pillar = null, Options = (q.Options ?? []).Select(o => o with { Value = null }).ToArray() }).ToArray(), Dimensions = null, Feedbacks = null };
        var answers = submission is null ? new Dictionary<string, string[]>() : JsonSerializer.Deserialize<Dictionary<string, string[]>>(Protector(protection).Unprotect(submission.ProtectedAnswers), NativeFormsModel.Json)!;
        return Results.Ok(new { form.Id, form.ActivityId, form.Kind, form.Version, form.Status, form.Revision, form.DayDate, form.ModuleId, form.LessonId, form.OpensAt, form.ClosesAt, content = safeContent, attemptRevision = submission?.Revision ?? 0, answers, completed = false, result = (object?)null });
    }
    private static async Task<IResult> Answer(Guid id, NativeAnswerInput input, bool final, HttpContext c, FoundationDbContext db, TimeProvider clock, IDataProtectionProvider protection)
    {
        var user = User(c); var ct = c.RequestAborted; await using var transaction = await db.Database.BeginTransactionAsync(ct); await Lock(db, ct);
        var form = await db.Set<NativeFormVersion>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (form is null) return Results.NotFound();
        var submission = await db.Set<NativeSubmission>().SingleOrDefaultAsync(x => x.UserId == user && x.FormVersionId == id, ct);
        if (submission?.SubmittedAt is not null)
        {
            if (final) return Results.Ok(new { status = "completed", submission.Revision, completed = true });
            return Results.Conflict(new { status = "immutable_submission" });
        }
        var reason = await Eligibility(db, form, user, clock.GetUtcNow(), submission is not null, ct);
        if (reason is not null) return Results.Json(new { status = reason }, statusCode: 403);
        if ((submission?.Revision ?? 0) != input.Revision) return Results.Conflict(new { status = "revision_conflict" });
        var content = NativeFormsModel.Content(form);
        var errors = NativeFormsValidation.Answers(content, input.Answers, final);
        if (errors.Count > 0) return Results.BadRequest(new { errors });
        object? result = null; var pointsAwarded = 0;
        if (final && form.Kind == "threefm") result = NativeFormsValidation.Calculate(content, input.Answers);
        var now = clock.GetUtcNow(); var protector = Protector(protection);
        if (submission is null) { submission = new NativeSubmission { Id = Guid.NewGuid(), FormVersionId = id, UserId = user, ProtectedAnswers = "", Revision = 0 }; db.Add(submission); }
        submission.ProtectedAnswers = protector.Protect(JsonSerializer.Serialize(input.Answers, NativeFormsModel.Json)); submission.UpdatedAt = now; submission.Revision++;
        if (final) { submission.SubmittedAt = now; submission.ProtectedResult = result is null ? null : protector.Protect(JsonSerializer.Serialize(result, NativeFormsModel.Json)); }
        await db.SaveChangesAsync(ct);
        if (final)
        {
            var completion = new ActivityCompletion { UserId = user, ActivityId = form.ActivityId, Kind = form.Kind, NativeSubmissionId = submission.Id, SubmittedAt = now, AcceptedAt = now };
            db.Add(completion); await db.SaveChangesAsync(ct);
            pointsAwarded = await Points.AwardNativeFormCompletion(db, completion, form.DayDate, ct);
        }
        await transaction.CommitAsync(ct);
        return Results.Ok(new { status = final ? "completed" : "saved", submission.Revision, completed = final, result, pointsAwarded });
    }
    private static async Task<IResult> ResultsStudent(HttpContext c, FoundationDbContext db, IDataProtectionProvider protection, int? page)
    {
        var user = User(c); var ct = c.RequestAborted;
        if (!await EntryPolicy.HasInitial(db, user, ct)) return Results.Json(new { status = "initial_required" }, statusCode: 403);
        var index = Math.Clamp(page ?? 0, 0, 100000);
        var rows = await (from s in db.Set<NativeSubmission>().AsNoTracking() join f in db.Set<NativeFormVersion>().AsNoTracking() on s.FormVersionId equals f.Id where s.UserId == user && s.SubmittedAt != null && s.ProtectedResult != null orderby s.SubmittedAt descending, s.Id select new { s.Id, s.FormVersionId, s.SubmittedAt, s.ProtectedResult, f.Content, f.Version }).Skip(index * 50).Take(51).ToListAsync(ct);
        return Results.Ok(new { items = rows.Take(50).Select(x => new { x.Id, x.FormVersionId, title = JsonSerializer.Deserialize<NativeContent>(x.Content, NativeFormsModel.Json)!.Title, x.Version, x.SubmittedAt, result = JsonSerializer.Deserialize<JsonElement>(Protector(protection).Unprotect(x.ProtectedResult!)) }), hasMore = rows.Count > 50 });
    }
    private static async Task<IResult> Responses(Guid id, int? page, FoundationDbContext db, IDataProtectionProvider protection, CancellationToken ct)
    {
        var index = Math.Clamp(page ?? 0, 0, 100000);
        var rows = await (from s in db.Set<NativeSubmission>().AsNoTracking() join u in db.Users on s.UserId equals u.Id where s.FormVersionId == id && s.SubmittedAt != null orderby s.SubmittedAt descending, s.Id select new { s.Id, s.UserId, u.Email, s.SubmittedAt, s.ProtectedAnswers, s.ProtectedResult }).Skip(index * 50).Take(51).ToListAsync(ct);
        return Results.Ok(new { items = rows.Take(50).Select(x => new { x.Id, x.UserId, x.Email, x.SubmittedAt, answers = JsonSerializer.Deserialize<JsonElement>(Protector(protection).Unprotect(x.ProtectedAnswers)), result = x.ProtectedResult is null ? (JsonElement?)null : JsonSerializer.Deserialize<JsonElement>(Protector(protection).Unprotect(x.ProtectedResult)) }), hasMore = rows.Count > 50 });
    }
    private static string Csv(string value)
    {
        if (value.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
    private static async Task<IResult> Export(Guid id, HttpContext c, FoundationDbContext db, TimeProvider clock, IDataProtectionProvider protection)
    {
        var ct = c.RequestAborted; var form = await db.Set<NativeFormVersion>().SingleOrDefaultAsync(f => f.Id == id, ct);
        if (form is null) return Results.NotFound();
        var questions = NativeFormsModel.Content(form).Questions;
        var rows = await (from s in db.Set<NativeSubmission>().AsNoTracking() join u in db.Users on s.UserId equals u.Id where s.FormVersionId == id && s.SubmittedAt != null orderby s.SubmittedAt, s.Id select new { u.Email, s.SubmittedAt, s.ProtectedAnswers }).Take(10001).ToListAsync(ct);
        if (rows.Count > 10000) return Results.Conflict(new { status = "export_limit_reached" });
        var csv = new StringBuilder(); csv.AppendLine(string.Join(",", new[] { "email", "submittedAt" }.Concat(questions.Select(q => q.Title)).Select(Csv)));
        foreach (var row in rows)
        {
            var answers = JsonSerializer.Deserialize<Dictionary<string, string[]>>(Protector(protection).Unprotect(row.ProtectedAnswers), NativeFormsModel.Json)!;
            csv.AppendLine(string.Join(",", new[] { row.Email ?? "", row.SubmittedAt!.Value.ToString("O", CultureInfo.InvariantCulture) }.Concat(questions.Select(q => answers.TryGetValue(q.Id, out var value) ? string.Join(" | ", value.Select(v => (q.Options ?? []).FirstOrDefault(o => o.Id == v)?.Label ?? v)) : "")).Select(Csv)));
        }
        Audit(db, form, User(c), "csv_exported", clock.GetUtcNow()); await db.SaveChangesAsync(ct);
        return Results.File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv; charset=utf-8", "respostas.csv");
    }
}
