using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class LearningMeeting
{
    public Guid Id { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public required string JoinUrl { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset OpensAt { get; set; }
    public DateTimeOffset ClosesAt { get; set; }
    public bool Published { get; set; }
    public bool Cancelled { get; set; }
    public bool Mediation { get; set; }
    public Guid? ClassId { get; set; }
}

public sealed class LearningNotice
{
    public Guid Id { get; set; }
    public Guid? MeetingId { get; set; }
    public required string Title { get; set; }
    public required string Text { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public bool Published { get; set; }
}

internal static class LearningMeetings
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<LearningMeeting>(entity =>
        {
            entity.ToTable("LearningMeetings", table => table.HasCheckConstraint("CK_LearningMeeting_Window",
                "\"OpensAt\" <= \"StartsAt\" AND \"StartsAt\" < \"ClosesAt\""));
            entity.Property(meeting => meeting.Title).HasMaxLength(180);
            entity.Property(meeting => meeting.Description).HasMaxLength(4000);
            entity.Property(meeting => meeting.JoinUrl).HasMaxLength(2048);
            entity.HasOne<LearningClass>().WithMany().HasForeignKey(meeting => meeting.ClassId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(meeting => meeting.StartsAt);
        });
        model.Entity<LearningNotice>(entity =>
        {
            entity.Property(notice => notice.Title).HasMaxLength(220);
            entity.Property(notice => notice.Text).HasMaxLength(4000);
            entity.HasOne<LearningMeeting>().WithMany().HasForeignKey(notice => notice.MeetingId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(notice => notice.CreatedAt);
        });
    }

    internal static void MapLearningMeetings(this WebApplication app)
    {
        var admin = LearningAccess.AdminGroup(app, "/api/admin/events");
        admin.MapGet("", AdminList);
        admin.MapPost("/meetings", SaveMeeting);
        admin.MapPost("/notices", SaveNotice);
        var student = LearningAccess.StudentGroup(app, "/api/student/events");
        student.MapGet("", StudentList);
        student.MapPost("/meetings/{id:guid}/join", Join);
    }

    internal sealed record MeetingInput(Guid? Id, string? Title, string? Description, string? JoinUrl, DateTimeOffset StartsAt,
        DateTimeOffset OpensAt, DateTimeOffset ClosesAt, bool Published, bool Cancelled, bool Mediation, Guid? ClassId);
    internal sealed record NoticeInput(Guid? Id, string? Title, string? Text, bool Published);

    private static async Task<IResult> AdminList(FoundationDbContext db, IHostEnvironment environment, CancellationToken cancellation) =>
        Results.Ok(new
        {
            meetings = await db.Set<LearningMeeting>().AsNoTracking().OrderByDescending(row => row.StartsAt).ToListAsync(cancellation),
            notices = await db.Set<LearningNotice>().AsNoTracking().OrderByDescending(row => row.CreatedAt).ToListAsync(cancellation),
            classes = await db.Set<LearningClass>().AsNoTracking().OrderBy(row => row.Name).Select(row => new { row.Id, row.Name }).ToListAsync(cancellation),
            videos = environment.IsDevelopment() ? await db.Set<LearningVideo>().Where(row => row.MeetingId != null)
                .Select(row => new { row.Id, row.MeetingId, row.AvailableFrom, row.AvailableUntil }).ToListAsync(cancellation) : null,
            localVideoEnabled = environment.IsDevelopment()
        });

    private static IQueryable<LearningMeeting> VisibleMeetings(FoundationDbContext db, string student) =>
        db.Set<LearningMeeting>().Where(meeting => meeting.Published && (meeting.ClassId == null ||
            db.Set<ClassEnrollment>().Any(enrollment => enrollment.ClassId == meeting.ClassId && enrollment.StudentId == student)));

    private static async Task<IResult> StudentList(ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock, IHostEnvironment environment,
        CancellationToken cancellation)
    {
        var student = LearningAccess.UserId(user);
        var now = clock.GetUtcNow();
        if (!await LearningAccess.ActiveGrants(db, student, now).AnyAsync(cancellation)) return Results.Forbid();
        var visible = VisibleMeetings(db, student);
        var videos = environment.IsDevelopment() ? LearningVideos.Available(db, student, 1, now) : db.Set<LearningVideo>().Where(_ => false);
        var meetings = await visible.AsNoTracking().OrderByDescending(row => row.StartsAt)
            .Select(row => new { row.Id, row.Title, row.Description, row.StartsAt, row.OpensAt, row.ClosesAt, row.Cancelled, row.Mediation,
                canJoin = !row.Cancelled && row.OpensAt <= now && now < row.ClosesAt,
                videoId = videos.Where(video => video.MeetingId == row.Id).Select(video => (Guid?)video.Id).FirstOrDefault() })
            .ToListAsync(cancellation);
        var notices = await db.Set<LearningNotice>().AsNoTracking().Where(row => row.Published &&
            (row.MeetingId == null || db.Set<LearningMeeting>().Any(meeting => meeting.Id == row.MeetingId &&
                (meeting.ClassId == null || db.Set<ClassEnrollment>().Any(enrollment => enrollment.ClassId == meeting.ClassId &&
                    enrollment.StudentId == student)))))
            .OrderByDescending(row => row.CreatedAt).Select(row => new { row.Id, row.Title, row.Text, row.CreatedAt })
            .Take(50).ToListAsync(cancellation);
        return Results.Ok(new { meetings, notices });
    }

    internal static bool IsMeetingUrl(string? value)
    {
        if (value is null || value.Length > 2048 || !Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length != 0) return false;
        var host = uri.IdnHost;
        return host == "meet.google.com" || host == "zoom.us" || host.EndsWith(".zoom.us", StringComparison.Ordinal);
    }

    private static Task<LearningMeeting?> LockMeeting(FoundationDbContext db, Guid id, CancellationToken cancellation) =>
        db.Set<LearningMeeting>().FromSqlInterpolated($"SELECT * FROM \"LearningMeetings\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellation);

    private static async Task<IResult> SaveMeeting(MeetingInput input, FoundationDbContext db, TimeProvider clock,
        CancellationToken cancellation)
    {
        var title = input.Title?.Trim();
        var description = input.Description?.Trim() ?? "";
        var url = input.JoinUrl?.Trim();
        if (title is null || title.Length is < 1 or > 180 || description.Length > 4000 || !IsMeetingUrl(url) ||
            input.OpensAt == default || input.StartsAt == default || input.OpensAt > input.StartsAt || input.StartsAt >= input.ClosesAt)
            return Results.BadRequest(new { status = "invalid_meeting" });
        if (input.ClassId is Guid classId && !await db.Set<LearningClass>().AnyAsync(row => row.Id == classId, cancellation))
            return Results.NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var meeting = input.Id is Guid id ? await LockMeeting(db, id, cancellation)
            : new LearningMeeting { Id = Guid.NewGuid(), Title = title, Description = description, JoinUrl = url! };
        if (meeting is null) return Results.NotFound();
        var existingNotice = meeting.Published || await db.Set<LearningNotice>().AnyAsync(notice => notice.MeetingId == meeting.Id, cancellation);
        if (existingNotice && meeting.ClassId != input.ClassId)
            return Results.Conflict(new { status = "published_audience_locked" });
        var caption = MeetingChange(meeting, input, url!);
        meeting.Title = title;
        meeting.Description = description;
        meeting.JoinUrl = url!;
        meeting.StartsAt = input.StartsAt.ToUniversalTime();
        meeting.OpensAt = input.OpensAt.ToUniversalTime();
        meeting.ClosesAt = input.ClosesAt.ToUniversalTime();
        meeting.Published = input.Published;
        meeting.Cancelled = input.Cancelled;
        meeting.Mediation = input.Mediation;
        meeting.ClassId = input.ClassId;
        if (input.Id is null) db.Add(meeting);
        if (caption is not null) db.Add(new LearningNotice
        {
            Id = Guid.NewGuid(), MeetingId = meeting.Id, Title = $"{caption} · {meeting.Title}", Text = meeting.Description,
            CreatedAt = clock.GetUtcNow(), Published = true
        });
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { meeting.Id });
    }

    private static string? MeetingChange(LearningMeeting existing, MeetingInput input, string url)
    {
        if (!existing.Published) return input.Published ? "Reunião publicada" : null;
        if (!input.Published) return "Reunião despublicada";
        if (existing.Cancelled != input.Cancelled) return input.Cancelled ? "Reunião cancelada" : "Reunião reativada";
        if (existing.StartsAt != input.StartsAt) return "Reunião reagendada";
        if (existing.OpensAt != input.OpensAt || existing.ClosesAt != input.ClosesAt || existing.JoinUrl != url)
            return "Acesso à reunião atualizado";
        return null;
    }

    private static async Task<IResult> SaveNotice(NoticeInput input, FoundationDbContext db, TimeProvider clock,
        CancellationToken cancellation)
    {
        var title = input.Title?.Trim();
        var body = input.Text?.Trim();
        if (title is null || title.Length is < 1 or > 220 || body is null || body.Length is < 1 or > 4000)
            return Results.BadRequest(new { status = "invalid_notice" });
        var notice = input.Id is Guid id ? await db.Set<LearningNotice>().FindAsync([id], cancellation)
            : new LearningNotice { Id = Guid.NewGuid(), Title = title, Text = body, CreatedAt = clock.GetUtcNow() };
        if (notice is null) return Results.NotFound();
        if (notice.MeetingId is not null) return Results.Conflict(new { status = "automatic_notice" });
        notice.Title = title;
        notice.Text = body;
        notice.Published = input.Published;
        if (input.Id is null) db.Add(notice);
        await db.SaveChangesAsync(cancellation);
        return Results.Ok(new { notice.Id });
    }

    private static async Task<IResult> Join(Guid id, HttpContext context, IAntiforgery csrf, FoundationDbContext db, TimeProvider clock,
        CancellationToken cancellation)
    {
        try { await csrf.ValidateRequestAsync(context); }
        catch (AntiforgeryValidationException) { return Results.BadRequest(new { status = "csrf_invalid" }); }
        var student = LearningAccess.UserId(context.User);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var meeting = await LockMeeting(db, id, cancellation);
        if (meeting is null || !await VisibleMeetings(db, student).AnyAsync(row => row.Id == id, cancellation)) return Results.NotFound();
        var now = clock.GetUtcNow();
        if (meeting.Cancelled || now < meeting.OpensAt || now >= meeting.ClosesAt ||
            !await LearningAccess.ActiveGrants(db, student, now).AnyAsync(cancellation)) return Results.Forbid();
        await Points.AwardMeetingClick(db, student, meeting.Id, now, cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { joinUrl = meeting.JoinUrl });
    }
}
