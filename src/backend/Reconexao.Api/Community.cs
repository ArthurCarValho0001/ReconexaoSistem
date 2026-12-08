using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class CommunitySettings
{
    public int Id { get; set; }
    public required string InviteUrl { get; set; }
}

internal static class Community
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<CommunitySettings>(entity =>
        {
            entity.ToTable("CommunitySettings", table => table.HasCheckConstraint("CK_CommunitySettings_One", "\"Id\" = 1"));
            entity.Property(settings => settings.Id).ValueGeneratedNever();
            entity.Property(settings => settings.InviteUrl).HasMaxLength(512);
        });
    }

    internal sealed record Input(string? InviteUrl);

    internal static void MapCommunity(this WebApplication app)
    {
        var admin = LearningAccess.AdminGroup(app, "/api/admin/community");
        admin.MapGet("", async (FoundationDbContext db, CancellationToken cancellation) =>
            Results.Ok(new { inviteUrl = await Read(db, cancellation) }));
        admin.MapPost("", Save);
        LearningAccess.StudentGroup(app, "/api/student/community").MapPost("/open", Open)
            .AddEndpointFilter(LearningAccess.VerifyCsrf);
    }

    private static Task<string?> Read(FoundationDbContext db, CancellationToken cancellation) =>
        db.Set<CommunitySettings>().Select(row => row.InviteUrl).SingleOrDefaultAsync(cancellation);

    internal static string? Normalize(string input)
    {
        var raw = input.Trim();
        const string prefix = "https://chat.whatsapp.com/";
        if (raw.Length > 512 || !raw.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;
        var code = raw[prefix.Length..];
        return code.Length > 0 && code.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') ? prefix + code : null;
    }

    private static async Task<IResult> Save(Input input, FoundationDbContext db, CancellationToken cancellation)
    {
        if (input.InviteUrl is null) return Results.BadRequest();
        if (input.InviteUrl.Trim().Length == 0)
            await db.Set<CommunitySettings>().Where(row => row.Id == 1).ExecuteDeleteAsync(cancellation);
        else
        {
            var url = Normalize(input.InviteUrl);
            if (url is null) return Results.BadRequest(new { status = "invalid_community_url" });
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "CommunitySettings" ("Id", "InviteUrl") VALUES (1, {url})
                ON CONFLICT ("Id") DO UPDATE SET "InviteUrl" = EXCLUDED."InviteUrl"
                """, cancellation);
        }
        return Results.Ok(new { saved = true });
    }

    private static async Task<IResult> Open(ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock, CancellationToken cancellation)
    {
        var student = LearningAccess.UserId(user);
        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (!await LearningAccess.ActiveGrants(db, student, now).AnyAsync(cancellation))
            return Results.Json(new { status = "access_required" }, statusCode: 403);
        var url = await Read(db, cancellation);
        var inviteUrl = url is null ? null : Normalize(url);
        if (inviteUrl is not null) await Points.AwardCommunityClick(db, student, now, cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { inviteUrl });
    }
}
