using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class RenewalPrice
{
    public long Id { get; set; }
    public long Cents { get; set; }
    public required string SetBy { get; set; }
    public DateTimeOffset SetAt { get; set; }
}

internal static class RenewalPricing
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<RenewalPrice>(entity =>
        {
            entity.ToTable(table => table.HasCheckConstraint("CK_RenewalPrice_Positive", "\"Cents\" > 0"));
            entity.HasOne<AppUser>().WithMany().HasForeignKey(price => price.SetBy).OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static Task<long?> Current(FoundationDbContext db, CancellationToken cancellation) =>
        db.Set<RenewalPrice>().OrderByDescending(price => price.Id).Select(price => (long?)price.Cents).FirstOrDefaultAsync(cancellation);

    internal sealed record Offer(long Id, long Cents);
    internal static Task<Offer?> CurrentOffer(FoundationDbContext db, CancellationToken cancellation) =>
        db.Set<RenewalPrice>().OrderByDescending(price => price.Id).Select(price => new Offer(price.Id, price.Cents)).FirstOrDefaultAsync(cancellation);

    internal static void MapRenewalPricing(this WebApplication app)
    {
        var admin = LearningAccess.AdminGroup(app, "/api/admin/renewal-price");
        admin.MapGet("", async (FoundationDbContext db, CancellationToken cancellation) => Results.Ok(new { cents = await Current(db, cancellation) }));
        admin.MapPost("", Save);
    }

    internal static Task LockOffer(FoundationDbContext db, CancellationToken cancellation) =>
        db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504031)", cancellation);

    internal sealed record PriceInput(long Cents);

    private static async Task<IResult> Save(PriceInput input, ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock,
        CancellationToken cancellation)
    {
        if (input.Cents <= 0 || input.Cents > 9007199254740991) return Results.BadRequest(new { status = "invalid_price" });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        await LockOffer(db, cancellation);
        var price = new RenewalPrice { Cents = input.Cents, SetBy = LearningAccess.UserId(user), SetAt = clock.GetUtcNow() };
        db.Add(price);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { cents = price.Cents });
    }
}
