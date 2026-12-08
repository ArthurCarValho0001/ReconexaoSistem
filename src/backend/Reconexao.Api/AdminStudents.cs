using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

internal static class AdminStudents
{
    internal static void MapAdminStudents(this WebApplication app) =>
        LearningAccess.AdminGroup(app, "/api/admin/students", writes: false).MapGet("", List);

    private static async Task<IResult> List(string? search, int? page, FoundationDbContext db, TimeProvider clock, CancellationToken cancellation)
    {
        const int size = 50;
        var index = page ?? 0;
        if (index < 0 || index > (int.MaxValue - size) / size || search?.Length > 256) return Results.BadRequest();
        var now = clock.GetUtcNow();
        var term = search?.Trim().ToUpperInvariant();
        var students = db.Users.AsNoTracking().Where(user => user.Role == "aluno");
        if (!string.IsNullOrEmpty(term)) students = students.Where(user => user.NormalizedEmail!.Contains(term));
        var rows = await students.OrderBy(user => user.NormalizedEmail).ThenBy(user => user.Id)
            .Select(user => new {
                user.Id, user.Email, user.LastLoginAt,
                activeUntil = db.Set<LearningGrant>().Where(grant => grant.StudentId == user.Id && grant.StartsAt <= now &&
                    grant.RevokedAt == null && grant.EndsAt > now).Max(grant => (DateTimeOffset?)grant.EndsAt),
                initialCompleted = db.Set<GoogleActivityCompletion>().Any(done => done.UserId == user.Id && done.Kind == "initial"),
                points = db.Set<PointAward>().Where(award => award.UserId == user.Id).Sum(award => (long)award.Points),
                classes = (from enrollment in db.Set<ClassEnrollment>()
                           join cohort in db.Set<LearningClass>() on enrollment.ClassId equals cohort.Id
                           where enrollment.StudentId == user.Id orderby cohort.Name, cohort.Id
                           select cohort.Name).ToList()
            }).Skip(index * size).Take(size + 1).ToListAsync(cancellation);
        return Results.Ok(new { items = rows.Take(size), hasNext = rows.Count > size });
    }
}
