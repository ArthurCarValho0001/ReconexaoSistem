using System.Data;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class PointAward
{
    public long Id { get; set; }
    public required string UserId { get; set; }
    public required string Kind { get; set; }
    public required string EventKey { get; set; }
    public long? CompletionId { get; set; }
    public Guid? MeetingId { get; set; }
    public Guid? VideoId { get; set; }
    public int Points { get; set; }
    public DateTimeOffset GrantedAt { get; set; }
}

public static class Points
{
    private const int AwardValue = 10;
    internal const int ProgressionTarget = 200;

    internal static void ConfigurePoints(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PointAward>(entity =>
        {
            entity.ToTable("PointAwards", table =>
            {
                table.HasCheckConstraint("CK_PointAward_Value", "\"Points\" = 10");
                table.HasCheckConstraint("CK_PointAward_Source", """
                    ("Kind" IN ('initial', 'followup', 'common', 'day', 'threefm') AND "CompletionId" IS NOT NULL AND "MeetingId" IS NULL AND "VideoId" IS NULL)
                    OR ("Kind" = 'live' AND "CompletionId" IS NULL AND "MeetingId" IS NOT NULL AND "VideoId" IS NULL)
                    OR ("Kind" = 'community' AND "EventKey" = 'whatsapp' AND "CompletionId" IS NULL AND "MeetingId" IS NULL AND "VideoId" IS NULL)
                    OR ("Kind" IN ('lesson', 'recording') AND "CompletionId" IS NULL AND "MeetingId" IS NULL AND "VideoId" IS NOT NULL)
                    """);
            });
            entity.Property(award => award.Kind).HasMaxLength(16);
            entity.Property(award => award.EventKey).HasMaxLength(100);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(award => award.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<GoogleActivityCompletion>().WithOne().HasForeignKey<PointAward>(award => award.CompletionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<LearningMeeting>().WithMany().HasForeignKey(award => award.MeetingId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<LearningVideo>().WithMany().HasForeignKey(award => award.VideoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(award => new { award.UserId, award.Kind, award.EventKey }).IsUnique();
            entity.HasIndex(award => new { award.UserId, award.GrantedAt, award.Id }).IsDescending(false, true, true);
        });
    }

    internal static Task AwardCommunityClick(FoundationDbContext db, string student, DateTimeOffset now, CancellationToken cancellation) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PointAwards" ("UserId", "Kind", "EventKey", "Points", "GrantedAt")
            VALUES ({student}, 'community', 'whatsapp', {AwardValue}, {now})
            ON CONFLICT ("UserId", "Kind", "EventKey") DO NOTHING
            """, cancellation);

    internal static async Task AwardMeetingClick(FoundationDbContext db, string student, Guid meetingId, DateTimeOffset now,
        CancellationToken cancellation)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("O clique exige a transação da reunião.");
        var key = meetingId.ToString("N");
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PointAwards" ("UserId", "Kind", "EventKey", "MeetingId", "Points", "GrantedAt")
            VALUES ({student}, 'live', {key}, {meetingId}, {AwardValue}, {now})
            ON CONFLICT ("UserId", "Kind", "EventKey") DO NOTHING
            """, cancellation);
    }

    internal static async Task AwardVideo(FoundationDbContext db, string student, LearningVideo video, DateTimeOffset now,
        CancellationToken cancellation)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("O lançamento exige a transação da visualização.");
        var kind = video.LessonId is not null ? "lesson" : "recording";
        var key = (video.LessonId ?? video.MeetingId!.Value).ToString("N");
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PointAwards" ("UserId", "Kind", "EventKey", "VideoId", "Points", "GrantedAt")
            VALUES ({student}, {kind}, {key}, {video.Id}, {AwardValue}, {now})
            ON CONFLICT ("UserId", "Kind", "EventKey") DO NOTHING
            """, cancellation);
    }

    internal static async Task AwardNewFormCompletion(FoundationDbContext db, string userId, GoogleFormRegistration form, long revisionId, CancellationToken cancellation)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("O lançamento exige a transação da conclusão.");

        var key = form.Kind == "day"
            ? (form.DayDate ?? throw new InvalidOperationException("O Day exige uma data.")).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : form.ActivityId;

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PointAwards" ("UserId", "Kind", "EventKey", "CompletionId", "Points", "GrantedAt")
            SELECT "UserId", "Kind", {key}, "Id", {AwardValue}, "AcceptedAt"
            FROM "GoogleActivityCompletion"
            WHERE "UserId" = {userId} AND "ActivityId" = {form.ActivityId} AND "RevisionId" = {revisionId}
            ON CONFLICT ("UserId", "Kind", "EventKey") DO NOTHING
            """, cancellation);
    }

    internal static async Task AwardNativeFormCompletion(FoundationDbContext db, GoogleActivityCompletion completion, DateOnly? day, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("O lançamento exige transação.");
        var key = completion.Kind == "day" ? day!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : completion.ActivityId;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PointAwards" ("UserId", "Kind", "EventKey", "CompletionId", "Points", "GrantedAt")
            VALUES ({completion.UserId}, {completion.Kind}, {key}, {completion.Id}, {AwardValue}, {completion.AcceptedAt})
            ON CONFLICT ("UserId", "Kind", "EventKey") DO NOTHING
            """, ct);
    }

    public static void MapPoints(this WebApplication app)
    {
        app.MapGet("/api/pontos/meus", Summary).RequireAuthorization(policy => policy.RequireRole("aluno"));
    }

    private static async Task<IResult> Summary(ClaimsPrincipal user, FoundationDbContext db, CancellationToken cancellation)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var ownAwards = db.Set<PointAward>().AsNoTracking().Where(award => award.UserId == userId);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellation);
        var balance = await ownAwards.SumAsync(award => (long)award.Points, cancellation);
        var awards = await ownAwards.OrderByDescending(award => award.GrantedAt).ThenByDescending(award => award.Id)
            .Take(20).Select(award => new { award.Id, award.Kind, award.Points, award.GrantedAt }).ToListAsync(cancellation);
        await transaction.CommitAsync(cancellation);

        return Results.Ok(new
        {
            balance,
            target = ProgressionTarget,
            recent = awards.Select(award => new
            {
                id = award.Id.ToString(CultureInfo.InvariantCulture),
                label = award.Kind switch
                {
                    "initial" => "Questionário inicial",
                    "threefm" => "3FM com Propósito",
                    "followup" => "Acompanhamento",
                    "day" => "Reconexão Day",
                    "live" => "Acesso ao link de uma reunião",
                    "community" => "Acesso à comunidade no WhatsApp",
                    "lesson" => "Aula gravada",
                    "recording" => "Gravação de reunião",
                    _ => "Formulário de atividade"
                },
                award.Points,
                award.GrantedAt
            })
        });
    }
}
