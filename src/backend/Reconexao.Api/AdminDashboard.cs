using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public static class AdminDashboard
{
    public static void MapAdminDashboard(this WebApplication app)
    {
        app.MapGet("/api/admin/dashboard", Summary).RequireAuthorization(policy => policy.RequireRole("admin"));
    }

    private static async Task<IResult> Summary(FoundationDbContext db, TimeProvider clock, CancellationToken cancellation)
    {
        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellation);
        var initialCompletions = db.Set<GoogleActivityCompletion>().Where(completion => completion.Kind == "initial");
        var studentsAtTarget = db.Set<PointAward>().GroupBy(award => award.UserId)
            .Where(group => group.Sum(award => (long)award.Points) >= Points.ProgressionTarget)
            .Select(group => group.Key);
        var recentStart = now.AddDays(-30);
        var recentAwards = db.Set<PointAward>().Where(award => award.GrantedAt > recentStart && award.GrantedAt <= now);
        var activeGrants = db.Set<LearningGrant>().Where(grant => grant.RevokedAt == null && grant.StartsAt <= now && grant.EndsAt > now);
        var counts = await db.Users.AsNoTracking().Where(user => user.Role == "aluno")
            .GroupBy(_ => 1)
            .Select(group => new DashboardCounts(
                group.Count(),
                group.Count(user => initialCompletions.Any(completion => completion.UserId == user.Id)),
                group.Count(user => studentsAtTarget.Contains(user.Id)),
                group.Count(user => activeGrants.Any(grant => grant.StudentId == user.Id)),
                group.Count(user => !recentAwards.Any(award => award.UserId == user.Id)),
                group.Count(user => user.LastLoginAt <= recentStart),
                group.Count(user => user.LastLoginAt == null)))
            .SingleOrDefaultAsync(cancellation);
        var latestMeeting = await db.Set<LearningMeeting>().Where(meeting => meeting.Published && !meeting.Cancelled && meeting.StartsAt <= now)
            .OrderByDescending(meeting => meeting.StartsAt).ThenBy(meeting => meeting.Id)
            .Select(meeting => new { meeting.Title, meeting.StartsAt,
                clicks = db.Set<PointAward>().Count(award => award.MeetingId == meeting.Id) })
            .FirstOrDefaultAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        var summary = counts ?? new DashboardCounts(0, 0, 0, 0, 0, 0, 0);
        return Results.Ok(new { summary.Students, summary.InitialCompleted, summary.PointsTargetReached, summary.ActiveAccess,
            summary.WithoutRecentPoints, summary.LastLoginAtLeast30DaysAgo, summary.UnknownLastLogin, latestMeeting });
    }

    private sealed record DashboardCounts(int Students, int InitialCompleted, int PointsTargetReached, int ActiveAccess,
        int WithoutRecentPoints, int LastLoginAtLeast30DaysAgo, int UnknownLastLogin);
}
