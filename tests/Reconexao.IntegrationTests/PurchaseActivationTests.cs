using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests
{
    [Fact]
    public async Task RenewalCheckoutKeepsOriginalOfferOnReplayAndDefersChangedOffers()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        using var owner = Client();
        await Login(owner, admin);
        try
        {
            await Post(owner, "/api/admin/renewal-price", new { cents = 9000 });
            var first = (await RenewalPricing.CurrentOffer(db, default))!;
            var checkout = new PurchasePayments.VerifiedCheckout("test", Guid.NewGuid().ToString("N"), student.Email!, "BRL", first.Cents);
            var pending = await PurchasePayments.RegisterRenewalCheckout(db, checkout, first.Id, clock.Now, default);
            Assert.Equal("pending", pending.Status);
            createdPurchases.Add(pending.OrderId!.Value);
            await Post(owner, "/api/admin/renewal-price", new { cents = 9900 });
            Assert.Equal(pending, await PurchasePayments.RegisterRenewalCheckout(db, checkout, first.Id, clock.Now, default));
            var changed = await PurchasePayments.RegisterRenewalCheckout(db, checkout with { OrderRef = Guid.NewGuid().ToString("N") },
                first.Id, clock.Now, default);
            Assert.Equal("renewal_offer_pending_review", changed.Status);
            var order = await db.Set<PurchaseOrder>().SingleAsync(row => row.Id == pending.OrderId);
            Assert.Equal(first.Id, order.RenewalPriceId);
            Assert.Equal(first.Cents, order.AmountCents);
        }
        finally
        {
            await db.Set<PurchaseOrder>().Where(row => createdPurchases.Contains(row.Id)).ExecuteDeleteAsync();
            await db.Set<RenewalPrice>().Where(row => row.SetBy == admin.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task ConfirmedPurchaseForExistingEmailAppearsForReviewWithoutCreatingAGrant()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var checkout = new PurchasePayments.VerifiedCheckout("test", Guid.NewGuid().ToString("N"), student.Email!, "BRL", 1000);
        var pending = await PurchasePayments.RegisterInitialCheckout(db, checkout, clock.Now, default);
        var orderId = pending.OrderId!.Value;
        createdPurchases.Add(orderId);
        var confirmation = new PurchasePayments.VerifiedEvent("test", checkout.OrderRef, Guid.NewGuid().ToString("N"), "confirmed", 1000);
        await PurchasePayments.RecordVerifiedEvent(db, scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>(), confirmation, clock.Now, default);
        using var owner = Client();
        await Login(owner, admin);
        var orders = await owner.GetFromJsonAsync<JsonElement[]>("/api/admin/payments?email=" + Uri.EscapeDataString(student.Email!));
        Assert.True(orders!.Single(order => order.GetProperty("id").GetGuid() == orderId).GetProperty("requiresAccountReview").GetBoolean());
        Assert.False(await db.Set<LearningGrant>().AnyAsync(grant => grant.PurchaseOrderId == orderId));
    }

    [Fact]
    public async Task ConfirmReissueAndActivatePreserveOneOrderAndOneGrant()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        var protection = scope.ServiceProvider.GetRequiredService<IDataProtectionProvider>();
        var email = $"activation-{Guid.NewGuid():N}@example.test";
        var checkout = new PurchasePayments.VerifiedCheckout("test", Guid.NewGuid().ToString("N"), email, "BRL", 1000);
        var pending = await PurchasePayments.RegisterInitialCheckout(db, checkout, clock.Now, default);
        var orderId = pending.OrderId!.Value;
        createdPurchases.Add(orderId);
        using var owner = Client();
        using var guest = Client();
        await Login(owner, admin);
        try
        {
            Assert.Equal(pending, await PurchasePayments.RegisterInitialCheckout(db, checkout, clock.Now, default));
            var confirmed = new PurchasePayments.VerifiedEvent(checkout.Provider, checkout.OrderRef, "ok-" + orderId.ToString("N"), "confirmed", 1000);
            Assert.Equal("confirmed", await PurchasePayments.RecordVerifiedEvent(db, protection, confirmed, clock.Now, default));
            Assert.Equal("duplicate", await PurchasePayments.RecordVerifiedEvent(db, protection, confirmed, clock.Now, default));
            async Task<string> Code(Guid id)
            {
                var mail = await db.Set<NotificationEmail>().AsNoTracking().SingleAsync(row => row.InvitationId == id);
                var body = JsonSerializer.Deserialize<NotificationOutbox.NotificationInvite>(
                    NotificationOutbox.Protector(protection).Unprotect(mail.ProtectedContent!))!;
                return body.ActivationUrl["/#ativar=".Length..];
            }
            var invites = db.Set<PurchaseActivationInvitation>().AsNoTracking().Where(row => row.OrderId == orderId);
            var old = await Code((await invites.SingleAsync()).Id);
            var request = new { requestId = Guid.NewGuid() };
            var route = $"/api/admin/payments/{orderId}/invitation";
            Assert.Equal(HttpStatusCode.OK, (await Post(owner, route, request)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Post(owner, route, request)).StatusCode);
            Assert.Equal(2, await invites.CountAsync());
            var code = await Code((await invites.SingleAsync(row => row.InvalidatedAt == null)).Id);
            const string activate = "/api/auth/activate";
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(guest, activate, new { code = old, password })).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await Post(guest, activate, new { code, password })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await Post(guest, activate, new { code, password })).StatusCode);
            var grant = await db.Set<LearningGrant>().SingleAsync(row => row.PurchaseOrderId == orderId);
            Assert.Equal(LearningAccess.FirstPeriodEnd(grant.StartsAt), grant.EndsAt);
            Assert.Null(grant.GrantedBy);
        }
        finally
        {
            var invitations = db.Set<PurchaseActivationInvitation>().Where(row => row.OrderId == orderId);
            await db.Set<NotificationEmail>().Where(row => invitations.Any(invite => invite.Id == row.InvitationId)).ExecuteDeleteAsync();
            await db.Set<LearningGrant>().Where(row => row.PurchaseOrderId == orderId).ExecuteDeleteAsync();
            await db.Users.Where(user => user.NormalizedEmail == email.ToUpperInvariant()).ExecuteDeleteAsync();
        }
    }
}
