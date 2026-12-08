using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

internal static class PointsRanking
{
    internal static void MapPointsRanking(this WebApplication app) =>
        LearningAccess.AdminGroup(app, "/api/admin/ranking", writes: false).MapGet("", Read);

    private static async Task<IResult> Read(int? page, FoundationDbContext db, CancellationToken cancellation)
    {
        const int pageSize = 50;
        var offset = page.GetValueOrDefault();
        if (offset < 0 || offset > (int.MaxValue - pageSize) / pageSize) return Results.BadRequest();
        var awarded = db.Set<PointAward>().GroupBy(award => award.UserId)
            .Select(group => new { StudentId = group.Key, Balance = group.Sum(award => (long)award.Points) });
        var query = from user in db.Users.AsNoTracking()
                    where user.Role == "aluno"
                    join score in awarded on user.Id equals score.StudentId into balances
                    from score in balances.DefaultIfEmpty()
                    let balance = (long?)score.Balance ?? 0
                    orderby balance descending, user.Id
                    select new { studentId = user.Id, user.Email, balance };
        var rows = await query.Skip(offset * pageSize).Take(pageSize + 1).ToListAsync(cancellation);
        return Results.Ok(new { items = rows.Take(pageSize), hasNext = rows.Count > pageSize });
    }
}
