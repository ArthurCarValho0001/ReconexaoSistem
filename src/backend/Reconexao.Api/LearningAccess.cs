using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class LearningGrant
{
    public Guid Id { get; set; }
    public required string StudentId { get; set; }
    public string? GrantedBy { get; set; }
    public required string Reason { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? PurchaseOrderId { get; set; }
}

internal static class LearningAccess
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<LearningGrant>(entity =>
        {
            entity.ToTable("LearningGrants", table =>
            {
                table.HasCheckConstraint("CK_LearningGrant_Period", "\"EndsAt\" > \"StartsAt\"");
                table.HasCheckConstraint("CK_LearningGrant_Source", "\"PurchaseOrderId\" IS NOT NULL OR \"GrantedBy\" IS NOT NULL");
            });
            entity.Property(grant => grant.Id).ValueGeneratedNever();
            entity.Property(grant => grant.Reason).HasMaxLength(500);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(grant => grant.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(grant => grant.GrantedBy).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PurchaseOrder>().WithOne().HasForeignKey<LearningGrant>(grant => grant.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(grant => new { grant.StudentId, grant.EndsAt });
        });
    }

    internal static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;

    internal static RouteGroupBuilder AdminGroup(WebApplication app, string prefix, bool writes = true)
    {
        var group = app.MapGroup(prefix).RequireAuthorization(policy => policy.RequireRole("admin"));
        if (writes) group.AddEndpointFilter(VerifyCsrf);
        return group;
    }

    internal static async ValueTask<object?> VerifyCsrf(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (!HttpMethods.IsGet(http.Request.Method))
        {
            try { await http.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(http); }
            catch (AntiforgeryValidationException) { return Results.BadRequest(new { status = "csrf_invalid" }); }
        }
        return await next(context);
    }

    internal static RouteGroupBuilder StudentGroup(WebApplication app, string prefix) =>
        app.MapGroup(prefix).RequireAuthorization(policy => policy.RequireRole("aluno"));

    internal static IQueryable<LearningGrant> ActiveGrants(FoundationDbContext db, string student, DateTimeOffset now) =>
        db.Set<LearningGrant>().Where(grant => grant.StudentId == student && grant.RevokedAt == null &&
            grant.StartsAt <= now && grant.EndsAt > now);

    internal static bool LevelAllowed(int level, bool hasAccess, long points) =>
        hasAccess && (level == 1 || level == 2 && points >= Points.ProgressionTarget);

    internal static async Task<int> HighestLevel(FoundationDbContext db, string student, DateTimeOffset now, CancellationToken cancellation)
    {
        if (!await ActiveGrants(db, student, now).AnyAsync(cancellation)) return 0;
        var points = await db.Set<PointAward>().Where(award => award.UserId == student)
            .SumAsync(award => (long)award.Points, cancellation);
        return LevelAllowed(2, true, points) ? 2 : 1;
    }

    internal static void MapLearningAccess(this WebApplication app)
    {
        var admin = AdminGroup(app, "/api/admin/learning/access");
        admin.MapGet("", ListGrants);
        admin.MapGet("/expirations", Expirations);
        admin.MapPost("/manual", GrantManualAccess);
        StudentGroup(app, "/api/student/learning").MapGet("/access", AccessSummary)
            .WithMetadata(BeforeInitialAllowed.Instance);
    }

    private static async Task<IResult> AccessSummary(ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock, CancellationToken cancellation)
    {
        var student = UserId(user);
        var now = clock.GetUtcNow();
        var activeUntil = await ActiveGrants(db, student, now).MaxAsync(grant => (DateTimeOffset?)grant.EndsAt, cancellation);
        var latestEnd = activeUntil ?? await db.Set<LearningGrant>().Where(grant => grant.StudentId == student &&
            grant.RevokedAt == null && grant.StartsAt <= now && grant.EndsAt <= now)
            .MaxAsync(grant => (DateTimeOffset?)grant.EndsAt, cancellation);
        var initialCompleted = await EntryPolicy.HasInitial(db, student, cancellation);
        var highestLevel = activeUntil is not null && initialCompleted ? await HighestLevel(db, student, now, cancellation) : 0;
        var warning = latestEnd is not DateTimeOffset end ? null : end <= now ? "expired" :
            TimeZoneInfo.ConvertTime(end, Brasilia).Date <= TimeZoneInfo.ConvertTime(now, Brasilia).Date.AddDays(60) ? "expires_soon" : null;
        var offer = await RenewalPricing.CurrentOffer(db, cancellation);
        return Results.Ok(new { activeUntil, latestEnd, initialCompleted, highestLevel, warning,
            renewalPriceCents = offer?.Cents, renewalOfferId = offer?.Id.ToString(System.Globalization.CultureInfo.InvariantCulture) });
    }

    private static async Task<IResult> Expirations(int? page, FoundationDbContext db, TimeProvider clock, CancellationToken cancellation)
    {
        var index = page ?? 1;
        const int pageSize = 50;
        if (index < 1 || index > int.MaxValue / pageSize) return Results.BadRequest();
        var now = clock.GetUtcNow();
        var dueGrants = db.Database.SqlQuery<Guid>($"""
            SELECT "GrantId" AS "Value" FROM "AccessNoticeSchedule"
            WHERE "Kind" = 'expires_soon' AND "DueAt" <= {now}
            """);
        var ends = db.Set<LearningGrant>().Where(grant => grant.RevokedAt == null && grant.StartsAt <= now)
            .GroupBy(grant => grant.StudentId)
            .Select(group => new { StudentId = group.Key, End = group.Max(grant => grant.EndsAt) });
        var rows = await (from end in ends
                          join student in db.Users on end.StudentId equals student.Id
                          where student.Role == "aluno" && db.Set<LearningGrant>().Any(grant =>
                              grant.StudentId == student.Id && grant.RevokedAt == null && grant.StartsAt <= now &&
                              grant.EndsAt == end.End && dueGrants.Contains(grant.Id))
                          orderby end.End <= now, end.End descending, student.Id
                          select new { student.Email, endsAt = end.End, expired = end.End <= now })
            .Skip((index - 1) * pageSize).Take(pageSize + 1).ToListAsync(cancellation);
        return Results.Ok(new { items = rows.Take(pageSize), hasMore = rows.Count > pageSize });
    }

    private static async Task<IResult> ListGrants(string email, FoundationDbContext db, CancellationToken cancellation)
    {
        var student = await FindStudent(db, email, cancellation);
        if (student is null) return Results.NotFound();
        var grants = await db.Set<LearningGrant>().AsNoTracking().Where(grant => grant.StudentId == student)
            .OrderByDescending(grant => grant.StartsAt).ThenBy(grant => grant.Id).Take(100)
            .Select(grant => new { grant.Id, grant.Reason, grant.StartsAt, grant.EndsAt, grant.RevokedAt })
            .ToListAsync(cancellation);
        return Results.Ok(grants);
    }

    internal sealed record ManualGrant(Guid RequestId, string? Email, string? Reason);

    private static async Task<IResult> GrantManualAccess(ManualGrant input, ClaimsPrincipal user, FoundationDbContext db,
        TimeProvider clock, CancellationToken cancellation)
    {
        var reason = input.Reason?.Trim();
        if (input.RequestId == Guid.Empty || reason is null || reason.Length is < 1 or > 500)
            return Results.BadRequest(new { status = "invalid_grant" });
        var student = await FindStudent(db, input.Email, cancellation);
        if (student is null) return Results.NotFound();
        var admin = UserId(user);
        var previous = await db.Set<LearningGrant>().FindAsync([input.RequestId], cancellation);
        if (previous is not null) return GrantResult(previous, student, admin, reason);
        var start = clock.GetUtcNow();
        if (FirstPeriodEnd(start) is not DateTimeOffset end)
            return Results.Conflict(new { status = "grant_calendar_pending" });
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "LearningGrants" ("Id", "StudentId", "GrantedBy", "Reason", "StartsAt", "EndsAt")
            VALUES ({input.RequestId}, {student}, {admin}, {reason}, {start}, {end})
            ON CONFLICT ("Id") DO NOTHING
            """, cancellation);
        var saved = await db.Set<LearningGrant>().SingleAsync(grant => grant.Id == input.RequestId, cancellation);
        return GrantResult(saved, student, admin, reason);
    }

    private static IResult GrantResult(LearningGrant saved, string student, string admin, string reason)
    {
        if (saved.PurchaseOrderId is not null || saved.StudentId != student || saved.GrantedBy != admin || saved.Reason != reason)
            return Results.Conflict(new { status = "request_id_used" });
        return Results.Ok(new { saved.Id, saved.StartsAt, saved.EndsAt });
    }

    private static readonly TimeZoneInfo Brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    internal static DateTimeOffset? FirstPeriodEnd(DateTimeOffset start)
    {
        var local = TimeZoneInfo.ConvertTime(start, Brasilia).DateTime;
        if (local.Month == 2 && local.Day == 29) return null;
        var localEnd = local.AddYears(2);
        if (Brasilia.IsInvalidTime(localEnd) || Brasilia.IsAmbiguousTime(localEnd)) return null;
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localEnd, Brasilia));
    }

    internal static Task<string?> FindStudent(FoundationDbContext db, string? email, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256) return Task.FromResult<string?>(null);
        var normalized = email.Trim().ToUpperInvariant();
        return db.Users.Where(user => user.Role == "aluno" && user.NormalizedEmail == normalized)
            .Select(user => user.Id).SingleOrDefaultAsync(cancellation);
    }
}
