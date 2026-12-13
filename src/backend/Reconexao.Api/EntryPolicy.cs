using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class BeforeInitialAllowed
{
    public static BeforeInitialAllowed Instance { get; } = new();
    private BeforeInitialAllowed() { }
}

public sealed record EntryInitialDto(string ActivityId, Guid RegistrationId, int Version, bool Available, string? FormUrl);
public sealed record EntryFollowUpDto(string ActivityId, Guid RegistrationId, int Version, bool Available, DateTimeOffset? AvailableAt, bool Completed, string? FormUrl, string? Reason);
public sealed record EntryDayDto(DateOnly Date, bool Completed, IReadOnlyList<EntryInitialDto> Forms);
public sealed record EntryExerciseDto(string ActivityId, Guid RegistrationId, int Version, bool Available, string? FormUrl, bool Completed);
public sealed record EntryNativeInitialDto(Guid Id, string Title, bool Available);
public sealed record StudentEntryDto(bool InitialCompleted, string Status, EntryInitialDto? Initial, IReadOnlyList<EntryFollowUpDto> FollowUps,
    EntryDayDto? Day, IReadOnlyList<EntryExerciseDto> Exercises, EntryNativeInitialDto? NativeInitial = null);

public static class EntryPolicy
{
    private static readonly TimeZoneInfo Brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
    private static readonly HashSet<(string Method, string Pattern)> AccountRoutes =
    [
        ("GET", "/api/auth/csrf"), ("GET", "/api/auth/session"),
        ("POST", "/api/auth/login"), ("POST", "/api/auth/logout"),
        ("POST", "/api/auth/forgot-password"), ("POST", "/api/auth/reset-password")
    ];

    public static Task<bool> HasInitial(FoundationDbContext db, string userId, CancellationToken cancellation) =>
        db.Set<GoogleActivityCompletion>().AsNoTracking().AnyAsync(x => x.UserId == userId && x.Kind == "initial", cancellation);

    public static DateTimeOffset? FollowUpAvailableAt(DateTimeOffset initialSubmission)
    {
        var local = DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(initialSubmission, Brasilia).DateTime.AddDays(30), DateTimeKind.Unspecified);
        if (Brasilia.IsInvalidTime(local) || Brasilia.IsAmbiguousTime(local)) return null;
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, Brasilia), TimeSpan.Zero);
    }

    public static void UseInitialEntryGate(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (context.User.Identity?.IsAuthenticated != true || !context.User.IsInRole("aluno")) { await next(context); return; }
            var endpoint = context.GetEndpoint();
            if (endpoint is null || endpoint.Metadata.GetMetadata<BeforeInitialAllowed>() is not null ||
                (endpoint is RouteEndpoint route && AccountRoutes.Contains((context.Request.Method, route.RoutePattern.RawText ?? "")))) { await next(context); return; }
            var db = context.RequestServices.GetRequiredService<FoundationDbContext>();
            var user = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            if (await HasInitial(db, user, context.RequestAborted)) { await next(context); return; }
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { status = "initial_required" }, context.RequestAborted);
        });
    }

    public static void MapStudentEntry(this WebApplication app)
    {
        var student = app.MapGroup("/api/student").RequireAuthorization(p => p.RequireRole("aluno"));
        student.MapGet("/entry", Summary).WithMetadata(BeforeInitialAllowed.Instance);
        student.MapGet("/forms/{id:guid}/open", Open).WithMetadata(BeforeInitialAllowed.Instance);
        student.MapGet("/help", () => Results.Ok(new { message = "Se precisar de ajuda para vincular sua conta Google ou responder ao inicial, procure a administração." })).WithMetadata(BeforeInitialAllowed.Instance);
        student.MapGet("/access", () => Results.Ok(new { message = "Para regularizar seu acesso, procure a administração. Não há pagamento ou liberação automática nesta tela." })).WithMetadata(BeforeInitialAllowed.Instance);
    }

    private static async Task<IResult> Summary(HttpContext context, FoundationDbContext db, IConfiguration config, TimeProvider clock)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var completions = await db.Set<GoogleActivityCompletion>().AsNoTracking().Where(x => x.UserId == userId).ToListAsync(context.RequestAborted);
        var initialFact = completions.SingleOrDefault(x => x.Kind == "initial");
        var rows = await db.Set<GoogleFormRegistration>().AsNoTracking().Where(x => x.Status == "active" && (x.Kind == "initial" || x.Kind == "followup")).ToListAsync(context.RequestAborted);
        var latest = rows.GroupBy(x => x.ActivityId).Select(x => x.OrderByDescending(y => y.Version).First()).ToArray();
        var initial = latest.SingleOrDefault(x => x.Kind == "initial");
        var linked = await db.Set<GoogleIdentityLink>().AsNoTracking().AnyAsync(x => x.UserId == userId, context.RequestAborted);
        var google = GoogleIntegration.FormsEnabled(config);
        var due = initialFact is not null ? FollowUpAvailableAt(initialFact.SubmittedAt) : null;
        EntryInitialDto? initialDto = null;
        if (initial is not null)
        {
            var url = FormUrl(initial.Snapshot);
            var available = google && linked && initialFact is null && url is not null;
            initialDto = new(initial.ActivityId, initial.Id, initial.Version, available, available ? url : null);
        }
        var followUps = latest.Where(x => x.Kind == "followup").OrderBy(x => x.ActivityId, StringComparer.Ordinal).Select(x =>
        {
            var completed = completions.Any(c => c.ActivityId == x.ActivityId);
            var url = FormUrl(x.Snapshot);
            var reason = !google ? "google_disabled" : !linked ? "google_link_required" : initialFact is null ? "initial_required" : completed ? "activity_completed" : due is null ? "calendar_time_resolution_required" : clock.GetUtcNow() < due ? "followup_not_available" : url is null ? "form_unavailable" : null;
            var available = reason is null;
            return new EntryFollowUpDto(x.ActivityId, x.Id, x.Version, available, due, completed, available ? url : null, reason);
        }).ToArray();
        EntryDayDto? day = null;
        EntryExerciseDto[] exercises = [];
        if (initialFact is not null)
        {
            var now = clock.GetUtcNow();
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Brasilia).DateTime);
            var active = db.Set<GoogleFormRegistration>().AsNoTracking().Where(x => x.Status == "active");
            var todayForms = await active.Where(form => form.Kind == "day" && form.DayDate == today &&
                !active.Any(other => other.ActivityId == form.ActivityId && other.Version > form.Version))
                .OrderBy(form => form.ActivityId).ToListAsync(context.RequestAborted);
            if (todayForms.Count > 0)
            {
                var completed = todayForms.Any(form => completions.Any(fact => fact.ActivityId == form.ActivityId));
                var forms = todayForms.Select(form =>
                {
                    var url = FormUrl(form.Snapshot);
                    var available = google && linked && url is not null && !completions.Any(fact => fact.ActivityId == form.ActivityId);
                    return new EntryInitialDto(form.ActivityId, form.Id, form.Version, available, available ? url : null);
                }).ToArray();
                day = new EntryDayDto(today, completed, forms);
            }
            if (await LearningAccess.ActiveGrants(db, userId, now).AnyAsync(context.RequestAborted))
            {
                var common = await active.Where(form => form.Kind == "common" && form.ModuleId == null && form.LessonId == null &&
                    !active.Any(other => other.ActivityId == form.ActivityId && other.Version > form.Version))
                    .OrderBy(form => form.ActivityId).ToListAsync(context.RequestAborted);
                exercises = common.Select(form =>
                {
                    var completed = completions.Any(fact => fact.ActivityId == form.ActivityId);
                    var url = FormUrl(form.Snapshot);
                    var available = google && linked && !completed && url is not null;
                    return new EntryExerciseDto(form.ActivityId, form.Id, form.Version, available, available ? url : null, completed);
                }).ToArray();
            }
        }
        EntryNativeInitialDto? nativeInitial = null;
        if (initialFact is null && config.GetValue("NativeForms:Enabled", true))
        {
            var native = await db.Set<NativeFormVersion>().AsNoTracking().Where(x => x.Kind == "initial" && x.Status == "published")
                .OrderByDescending(x => x.Version).FirstOrDefaultAsync(context.RequestAborted);
            if (native is not null) nativeInitial = new(native.Id, NativeFormsModel.Content(native).Title,
                (native.OpensAt is null || native.OpensAt <= clock.GetUtcNow()) && (native.ClosesAt is null || native.ClosesAt > clock.GetUtcNow()));
        }
        return Results.Ok(new StudentEntryDto(initialFact is not null, initialFact is not null ? "completed" : initial is null && nativeInitial is null ? "initial_not_configured" : "initial_required", initialDto, followUps, day, exercises, nativeInitial));
    }

    private static async Task<IResult> Open(Guid id, HttpContext context, FoundationDbContext db, IConfiguration config, TimeProvider clock)
    {
        if (!GoogleIntegration.FormsEnabled(config)) return Results.Json(new { status = "google_disabled" }, statusCode: 503);
        var form = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Status == "active", context.RequestAborted);
        if (form is null || form.Kind == "proof") return Results.NotFound();
        var latest = await db.Set<GoogleFormRegistration>().AsNoTracking().Where(x => x.ActivityId == form.ActivityId && x.Status == "active").MaxAsync(x => x.Version, context.RequestAborted);
        if (latest != form.Version) return Results.NotFound();
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var completions = await db.Set<GoogleActivityCompletion>().AsNoTracking().Where(x => x.UserId == userId).ToListAsync(context.RequestAborted);
        var initial = completions.SingleOrDefault(x => x.Kind == "initial");
        if (form.Kind != "initial" && initial is null) return Results.Json(new { status = "initial_required" }, statusCode: 403);
        if (form.Kind == "common" && !await LearningAccess.ActiveGrants(db, userId, clock.GetUtcNow()).AnyAsync(context.RequestAborted))
            return Results.Json(new { status = "access_required" }, statusCode: 403);
        if ((form.ModuleId.HasValue || form.LessonId.HasValue) &&
            !await ExercisePlacement.Visible(db, await LearningAccess.HighestLevel(db, userId, clock.GetUtcNow(), context.RequestAborted))
                .AnyAsync(row => row.Id == id, context.RequestAborted)) return Results.NotFound();
        if (completions.Any(x => x.ActivityId == form.ActivityId)) return Results.Json(new { status = "activity_completed" }, statusCode: 403);
        if (form.Kind == "followup")
        {
            var due = FollowUpAvailableAt(initial!.SubmittedAt);
            if (due is null || clock.GetUtcNow() < due) return Results.Json(new { status = due is null ? "calendar_time_resolution_required" : "followup_not_available" }, statusCode: 403);
        }
        if (form.Kind == "day" && DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Brasilia).DateTime) != form.DayDate) return Results.Json(new { status = "outside_day" }, statusCode: 403);
        if (!await db.Set<GoogleIdentityLink>().AsNoTracking().AnyAsync(x => x.UserId == userId, context.RequestAborted)) return Results.Json(new { status = "google_link_required" }, statusCode: 403);
        var url = FormUrl(form.Snapshot);
        return url is null ? Results.Json(new { status = "form_unavailable" }, statusCode: 503) : Results.Ok(new { formUrl = url });
    }

    public static string? FormUrl(string snapshot)
    {
        try
        {
            using var json = JsonDocument.Parse(snapshot);
            var raw = GoogleTransport.String(json.RootElement, "responderUri");
            if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "docs.google.com" || uri.Port != 443 || uri.UserInfo.Length != 0) return null;
            var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var valid = segments.Length == 5 && segments[0] == "forms" && segments[1] == "d" && segments[2] == "e" && segments[4] == "viewform";
            valid |= segments.Length == 4 && segments[0] == "forms" && segments[1] == "d" && segments[3] == "viewform";
            if (!valid || segments.Any(x => !x.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))) return null;
            return new UriBuilder("https", "docs.google.com", -1, uri.AbsolutePath) { Query = "", Fragment = "" }.Uri.AbsoluteUri;
        }
        catch (JsonException) { return null; }
    }
}
