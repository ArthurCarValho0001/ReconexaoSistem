using System.Security.Claims;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
namespace Reconexao.Api;

public sealed class BeforeInitialAllowed
{
    public static BeforeInitialAllowed Instance { get; } = new();
    private BeforeInitialAllowed() { }
}
public sealed record EntryNativeInitialDto(Guid Id, string Title, bool Available);
public sealed record StudentEntryDto(bool InitialCompleted, string Status, EntryNativeInitialDto? NativeInitial);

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
        db.Set<ActivityCompletion>().AsNoTracking().AnyAsync(x => x.UserId == userId && x.Kind == "initial", cancellation);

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
        student.MapGet("/help", () => Results.Ok(new { message = "Se precisar de ajuda para responder ao questionário inicial, procure a administração." })).WithMetadata(BeforeInitialAllowed.Instance);
        student.MapGet("/access", () => Results.Ok(new { message = "Para regularizar seu acesso, procure a administração." })).WithMetadata(BeforeInitialAllowed.Instance);
    }
    private static async Task<IResult> Summary(HttpContext context, FoundationDbContext db, IConfiguration config, TimeProvider clock)
    {
        var completed = await HasInitial(db, context.User.FindFirstValue(ClaimTypes.NameIdentifier)!, context.RequestAborted);
        EntryNativeInitialDto? initial = null;
        if (!completed && config.GetValue("NativeForms:Enabled", true))
        {
            var form = await db.Set<NativeFormVersion>().AsNoTracking().Where(x => x.Kind == "initial" && x.Status == "published")
                .OrderByDescending(x => x.Version).FirstOrDefaultAsync(context.RequestAborted);
            if (form is not null) initial = new(form.Id, NativeFormsModel.Content(form).Title,
                (form.OpensAt is null || form.OpensAt <= clock.GetUtcNow()) && (form.ClosesAt is null || form.ClosesAt > clock.GetUtcNow()));
        }
        return Results.Ok(new StudentEntryDto(completed, completed ? "completed" : initial is null ? "initial_not_configured" : "initial_required", initial));
    }
}
