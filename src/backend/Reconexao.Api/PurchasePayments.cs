using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class PurchaseOrder
{
    public Guid Id { get; set; }
    public required string BuyerEmail { get; set; }
    public required string Provider { get; set; }
    public required string ProviderOrderRef { get; set; }
    public required string Kind { get; set; }
    public required string Status { get; set; }
    public long AmountCents { get; set; }
    public long? RenewalPriceId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public DateTimeOffset? ReversedAt { get; set; }
}

public sealed class PaymentEvent
{
    public long Id { get; set; }
    public Guid OrderId { get; set; }
    public required string Provider { get; set; }
    public required string EventRef { get; set; }
    public required string Kind { get; set; }
    public long AmountCents { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
}

internal static class PurchasePayments
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<PurchaseOrder>(entity =>
        {
            entity.ToTable("PurchaseOrders", table =>
            {
                table.HasCheckConstraint("CK_PurchaseOrder_Amount", "\"AmountCents\" > 0");
                table.HasCheckConstraint("CK_PurchaseOrder_Kind", "\"Kind\" IN ('initial', 'renewal')");
                table.HasCheckConstraint("CK_PurchaseOrder_Status", "\"Status\" IN ('pending', 'confirmed', 'refunded', 'chargeback')");
            });
            entity.Property(order => order.BuyerEmail).HasMaxLength(256);
            entity.Property(order => order.Provider).HasMaxLength(60);
            entity.Property(order => order.ProviderOrderRef).HasMaxLength(180);
            entity.Property(order => order.Kind).HasMaxLength(12);
            entity.Property(order => order.Status).HasMaxLength(12);
            entity.HasIndex(order => new { order.Provider, order.ProviderOrderRef }).IsUnique();
            entity.HasIndex(order => new { order.BuyerEmail, order.CreatedAt });
            entity.HasOne<RenewalPrice>().WithMany().HasForeignKey(order => order.RenewalPriceId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<PaymentEvent>(entity =>
        {
            entity.ToTable("PaymentEvents", table =>
            {
                table.HasCheckConstraint("CK_PaymentEvent_Kind", "\"Kind\" IN ('confirmed', 'refunded', 'chargeback')");
                table.HasCheckConstraint("CK_PaymentEvent_Amount", "\"AmountCents\" > 0");
            });
            entity.Property(item => item.Provider).HasMaxLength(60);
            entity.Property(item => item.EventRef).HasMaxLength(180);
            entity.Property(item => item.Kind).HasMaxLength(12);
            entity.HasOne<PurchaseOrder>().WithMany().HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(item => new { item.Provider, item.EventRef }).IsUnique();
        });
    }

    internal static void MapPurchasePayments(this WebApplication app) =>
        LearningAccess.AdminGroup(app, "/api/admin/payments", writes: false).MapGet("", Search);

    private static async Task<IResult> Search(string email, FoundationDbContext db, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256) return Results.BadRequest();
        var normalized = email.Trim().ToUpperInvariant();
        var orders = await db.Set<PurchaseOrder>().AsNoTracking().Where(order => order.BuyerEmail == normalized)
            .OrderByDescending(order => order.CreatedAt).ThenBy(order => order.Id).Take(100)
            .Select(order => new { order.Id, order.Kind, order.Status, order.AmountCents, order.CreatedAt, order.ConfirmedAt, order.ReversedAt,
                requiresAccountReview = order.Kind == "initial" && order.Status == "confirmed" &&
                    db.Users.Any(user => user.NormalizedEmail == order.BuyerEmail) &&
                    !db.Set<LearningGrant>().Any(grant => grant.PurchaseOrderId == order.Id),
                canReissue = order.Kind == "initial" && order.Status == "confirmed" &&
                    !db.Set<LearningGrant>().Any(grant => grant.PurchaseOrderId == order.Id) })
            .ToListAsync(cancellation);
        return Results.Ok(orders);
    }

    internal sealed record VerifiedEvent(string Provider, string OrderRef, string EventRef, string Kind, long AmountCents);

    internal sealed record VerifiedCheckout(string Provider, string OrderRef, string BuyerEmail, string Currency, long AmountCents);
    internal sealed record CheckoutResult(string Status, Guid? OrderId);

    // The provider adapter supplies the authoritative checkout identity, currency and amount.
    internal static async Task<CheckoutResult> RegisterInitialCheckout(FoundationDbContext db, VerifiedCheckout checkout,
        DateTimeOffset now, CancellationToken cancellation)
        => await RegisterCheckout(db, checkout, null, now, cancellation);

    internal static async Task<CheckoutResult> RegisterRenewalCheckout(FoundationDbContext db, VerifiedCheckout checkout,
        long offerId, DateTimeOffset now, CancellationToken cancellation)
        => await RegisterCheckout(db, checkout, offerId, now, cancellation);

    private static async Task<CheckoutResult> RegisterCheckout(FoundationDbContext db, VerifiedCheckout checkout,
        long? offerId, DateTimeOffset now, CancellationToken cancellation)
    {
        if (checkout.Currency != "BRL" || checkout.AmountCents <= 0 ||
            string.IsNullOrWhiteSpace(checkout.Provider) || checkout.Provider.Length > 60 ||
            string.IsNullOrWhiteSpace(checkout.OrderRef) || checkout.OrderRef.Length > 180 ||
            string.IsNullOrWhiteSpace(checkout.BuyerEmail) || checkout.BuyerEmail.Length > 254 ||
            !System.Net.Mail.MailAddress.TryCreate(checkout.BuyerEmail, out var address) ||
            !string.Equals(address.Address, checkout.BuyerEmail, StringComparison.OrdinalIgnoreCase))
            return new("invalid_checkout", null);
        var email = checkout.BuyerEmail.ToUpperInvariant();
        var proposedId = Guid.NewGuid();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var kind = offerId.HasValue ? "renewal" : "initial";
        if (offerId.HasValue)
        {
            await RenewalPricing.LockOffer(db, cancellation);
            var recorded = await db.Set<PurchaseOrder>().AsNoTracking().SingleOrDefaultAsync(row =>
                row.Provider == checkout.Provider && row.ProviderOrderRef == checkout.OrderRef, cancellation);
            if (recorded is not null) return Match(recorded);
            if (!await db.Users.AnyAsync(user => user.Role == "aluno" && user.NormalizedEmail == email, cancellation))
                return new("renewal_account_unavailable", null);
            var offer = await RenewalPricing.CurrentOffer(db, cancellation);
            if (offer is null || offer.Id != offerId || offer.Cents != checkout.AmountCents)
                return new("renewal_offer_pending_review", null);
        }
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PurchaseOrders" ("Id", "BuyerEmail", "Provider", "ProviderOrderRef", "Kind", "Status", "AmountCents", "CreatedAt", "RenewalPriceId")
            VALUES ({proposedId}, {email}, {checkout.Provider}, {checkout.OrderRef}, {kind}, 'pending', {checkout.AmountCents}, {now}, {offerId})
            ON CONFLICT ("Provider", "ProviderOrderRef") DO NOTHING
            """, cancellation);
        var order = await db.Set<PurchaseOrder>().AsNoTracking()
            .SingleAsync(row => row.Provider == checkout.Provider && row.ProviderOrderRef == checkout.OrderRef, cancellation);
        await transaction.CommitAsync(cancellation);
        return Match(order);

        CheckoutResult Match(PurchaseOrder existing) => existing.Kind == kind && existing.RenewalPriceId == offerId &&
            existing.BuyerEmail == email && existing.AmountCents == checkout.AmountCents
            ? new(existing.Status, existing.Id) : new("checkout_conflict", null);
    }

    // Called only after a provider adapter authenticates the event and validates the currency.
    internal static async Task<string> RecordVerifiedEvent(FoundationDbContext db, IDataProtectionProvider protection, VerifiedEvent input, DateTimeOffset now,
        CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(input.Provider) || input.Provider.Length > 60 ||
            string.IsNullOrWhiteSpace(input.OrderRef) || input.OrderRef.Length > 180 ||
            string.IsNullOrWhiteSpace(input.EventRef) || input.EventRef.Length > 180 ||
            input.Kind is not ("confirmed" or "refunded" or "chargeback") || input.AmountCents <= 0) return "invalid_event";
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var order = await db.Set<PurchaseOrder>().FromSqlInterpolated($"""
            SELECT * FROM "PurchaseOrders" WHERE "Provider" = {input.Provider} AND "ProviderOrderRef" = {input.OrderRef} FOR UPDATE
            """).SingleOrDefaultAsync(cancellation);
        if (order is null) return "order_unknown";
        if (order.AmountCents != input.AmountCents) return "amount_mismatch";
        if (order.Kind == "renewal" && input.Kind is "refunded" or "chargeback") return "renewal_reversal_pending_policy";
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PaymentEvents" ("OrderId", "Provider", "EventRef", "Kind", "AmountCents", "ReceivedAt")
            VALUES ({order.Id}, {input.Provider}, {input.EventRef}, {input.Kind}, {input.AmountCents}, {now})
            ON CONFLICT ("Provider", "EventRef") DO NOTHING
            """, cancellation);
        if (inserted == 0)
        {
            var existing = await db.Set<PaymentEvent>().AsNoTracking()
                .SingleAsync(row => row.Provider == input.Provider && row.EventRef == input.EventRef, cancellation);
            return existing.OrderId == order.Id && existing.Kind == input.Kind && existing.AmountCents == input.AmountCents
                ? "duplicate" : "event_conflict";
        }
        var state = NextStatus(order.Status, input.Kind);
        if (state != order.Status)
        {
            order.Status = state;
            if (state == "confirmed")
            {
                order.ConfirmedAt = now;
                if (order.Kind == "initial") await PurchaseActivation.Issue(db, protection, order, null, now, cancellation);
            }
            else
            {
                order.ReversedAt = now;
                await db.Set<PurchaseActivationInvitation>().Where(row => row.OrderId == order.Id && row.UsedAt == null && row.InvalidatedAt == null)
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.InvalidatedAt, now), cancellation);
                await db.Set<LearningGrant>().Where(grant => grant.PurchaseOrderId == order.Id && grant.RevokedAt == null)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(grant => grant.RevokedAt, now), cancellation);
            }
        }
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return state;
    }

    internal static string NextStatus(string current, string received)
    {
        if (current is "refunded" or "chargeback") return current;
        if (received == "confirmed") return "confirmed";
        return received is "refunded" or "chargeback" ? received : current;
    }
}
