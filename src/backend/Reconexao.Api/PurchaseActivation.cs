using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Reconexao.Api;

public sealed class PurchaseActivationInvitation
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid? RequestId { get; set; }
    public required byte[] TokenHash { get; set; }
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
    public DateTimeOffset? InvalidatedAt { get; set; }
}

internal static class PurchaseActivation
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<PurchaseActivationInvitation>(entity =>
        {
            entity.ToTable("PurchaseActivationInvitations");
            entity.Property(row => row.Id).ValueGeneratedNever();
            entity.HasOne<PurchaseOrder>().WithMany().HasForeignKey(row => row.OrderId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(row => new { row.OrderId, row.RequestId }).IsUnique();
            entity.HasIndex(row => row.OrderId).IsUnique().HasFilter("\"UsedAt\" IS NULL AND \"InvalidatedAt\" IS NULL");
        });
    }

    internal static void MapPurchaseActivation(this WebApplication app)
    {
        LearningAccess.AdminGroup(app, "/api/admin/payments").MapPost("/{orderId:guid}/invitation", Reissue);
        app.MapPost("/api/auth/activate", Activate).AddEndpointFilter(LearningAccess.VerifyCsrf).RequireRateLimiting("auth");
    }

    internal static async Task Issue(FoundationDbContext db, IDataProtectionProvider protection, PurchaseOrder order,
        Guid? requestId, DateTimeOffset now, CancellationToken cancellation)
    {
        if (db.Database.CurrentTransaction is null || order.Kind != "initial" || order.Status != "confirmed")
            throw new InvalidOperationException("A emissão exige compra inicial confirmada em transação.");
        var secret = RandomNumberGenerator.GetBytes(32);
        var invitation = new PurchaseActivationInvitation {
            Id = Guid.NewGuid(), OrderId = order.Id, RequestId = requestId, TokenHash = SHA256.HashData(secret),
            IssuedAt = now, ExpiresAt = now.AddHours(24)
        };
        db.Add(invitation);
        await db.SaveChangesAsync(cancellation);
        var url = $"/#ativar={order.Id:N}.{invitation.Id:N}.{WebEncoders.Base64UrlEncode(secret)}";
        await NotificationOutbox.EnqueueActivation(db, protection, invitation.Id, order.BuyerEmail, url, now, cancellation);
    }

    internal sealed record ReissueInput(Guid RequestId);
    internal sealed record ActivationInput(string? Code, string? Password);

    private static Task<PurchaseOrder?> LockOrder(FoundationDbContext db, Guid orderId, CancellationToken cancellation) =>
        db.Set<PurchaseOrder>().FromSqlInterpolated($"SELECT * FROM \"PurchaseOrders\" WHERE \"Id\" = {orderId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellation);

    private static async Task<IResult> Reissue(Guid orderId, ReissueInput input, FoundationDbContext db,
        IDataProtectionProvider protection, TimeProvider clock, CancellationToken cancellation)
    {
        if (input.RequestId == Guid.Empty) return Results.BadRequest();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var order = await LockOrder(db, orderId, cancellation);
        if (order is null) return Results.NotFound();
        if (order.Kind != "initial" || order.Status != "confirmed" ||
            await db.Set<LearningGrant>().AnyAsync(row => row.PurchaseOrderId == orderId, cancellation))
            return Results.Conflict(new { status = "activation_unavailable" });
        var invitations = db.Set<PurchaseActivationInvitation>().Where(row => row.OrderId == orderId);
        if (await invitations.AnyAsync(row => row.RequestId == input.RequestId, cancellation))
            return Results.Ok(new { status = "queued" });
        var now = clock.GetUtcNow();
        await invitations.Where(row => row.UsedAt == null && row.InvalidatedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.InvalidatedAt, now), cancellation);
        await Issue(db, protection, order, input.RequestId, now, cancellation);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { status = "queued" });
    }

    private static IResult Invalid() => Results.BadRequest(new { status = "invalid_activation" });

    internal static bool TryReadCode(string? code, out Guid orderId, out Guid invitationId, out byte[] secret)
    {
        orderId = default;
        invitationId = default;
        secret = [];
        if (code is null || code.Length != 109 || code[32] != '.' || code[65] != '.' ||
            !Guid.TryParseExact(code[..32], "N", out orderId) || !Guid.TryParseExact(code[33..65], "N", out invitationId))
            return false;
        var encoded = code[66..];
        if (!encoded.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) return false;
        try { secret = WebEncoders.Base64UrlDecode(encoded); }
        catch (FormatException) { return false; }
        return secret.Length == 32 && WebEncoders.Base64UrlEncode(secret) == encoded;
    }

    private static async Task<IResult> Activate(ActivationInput input, HttpContext http, FoundationDbContext db,
        UserManager<AppUser> manager, TimeProvider clock, CancellationToken cancellation)
    {
        if (http.User.Identity?.IsAuthenticated == true) return Results.Conflict(new { status = "sign_out_before_activation" });
        if (input.Password is not { Length: > 0 and <= 256 } ||
            !TryReadCode(input.Code, out var orderId, out var invitationId, out var secret)) return Invalid();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var order = await LockOrder(db, orderId, cancellation);
        var now = clock.GetUtcNow();
        var invitation = await db.Set<PurchaseActivationInvitation>().SingleOrDefaultAsync(row =>
            row.OrderId == orderId && row.Id == invitationId, cancellation);
        if (order is not { Kind: "initial", Status: "confirmed" } || invitation is null ||
            invitation.UsedAt != null || invitation.InvalidatedAt != null || now >= invitation.ExpiresAt ||
            !CryptographicOperations.FixedTimeEquals(invitation.TokenHash, SHA256.HashData(secret))) return Invalid();
        if (await db.Set<LearningGrant>().AnyAsync(row => row.PurchaseOrderId == orderId, cancellation)) return Invalid();
        var end = LearningAccess.FirstPeriodEnd(now);
        if (end is null) return Results.Conflict(new { status = "grant_calendar_pending" });
        var email = order.BuyerEmail;
        if (await manager.FindByEmailAsync(email) is not null)
            return Results.Conflict(new { status = "contact_admin" });
        var student = new AppUser { UserName = email, Email = email, EmailConfirmed = true, Role = "aluno" };
        IdentityResult created;
        try { created = await manager.CreateAsync(student, input.Password); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Conflict(new { status = "contact_admin" });
        }
        if (!created.Succeeded) return created.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
            ? Results.BadRequest(new { status = "password_requirements" })
            : Results.Conflict(new { status = "contact_admin" });
        db.Add(new LearningGrant {
            Id = Guid.NewGuid(), StudentId = student.Id, GrantedBy = null, Reason = "Ativação de compra inicial",
            PurchaseOrderId = order.Id, StartsAt = now, EndsAt = end.Value
        });
        invitation.UsedAt = now;
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { status = "activated" });
    }
}
