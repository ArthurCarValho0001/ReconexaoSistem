using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Reconexao.Api;

internal sealed class NotificationService(FoundationDbContext db, TimeProvider clock, IDataProtectionProvider protection,
    INotificationDelivery delivery, IConfiguration configuration, IHostEnvironment environment)
{
    internal static TimeSpan RetryDelay(int attempts) =>
        TimeSpan.FromMinutes(Math.Min(360, 1 << Math.Clamp(attempts - 1, 0, 9)));

    internal async Task<int> Run(CancellationToken cancellation)
    {
        await NotificationOutbox.Collect(db, clock.GetUtcNow(), cancellation);
        if (!delivery.Available) return 0;
        var count = 0;
        while (count < 20 && await ProcessOne(cancellation)) count++;
        return count;
    }

    private async Task<bool> ProcessOne(CancellationToken cancellation)
    {
        await using var tx = await db.Database.BeginTransactionAsync(cancellation);
        var now = clock.GetUtcNow();
        var rows = await db.Set<NotificationEmail>().FromSqlInterpolated($"""
            SELECT * FROM "NotificationEmails" WHERE "Status" IN ('pending','retry') AND "NextAttemptAt" <= {now}
            ORDER BY "NextAttemptAt","Id" LIMIT 1 FOR UPDATE SKIP LOCKED
            """).ToListAsync(cancellation);
        var row = rows.SingleOrDefault();
        if (row is null) return false;
        row.Attempts++;
        try
        {
            var message = await Message(row, now, cancellation);
            if (message is null) row.Status = "cancelled";
            else
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
                timeout.CancelAfter(TimeSpan.FromSeconds(10));
                var receipt = await delivery.Deliver(row.Id, message, timeout.Token);
                row.Status = receipt switch
                {
                    NotificationReceipt.CapturedLocally when Auth.IsLocal(environment) => "captured_local",
                    NotificationReceipt.ProviderAccepted => "delivered",
                    _ => throw new InvalidOperationException("Confirmação de entrega inválida.")
                };
            }
            row.CompletedAt = now;
            row.ProtectedContent = null;
        }
        catch (Exception ex) when (!cancellation.IsCancellationRequested && ex is not OutOfMemoryException)
        {
            row.Status = "retry";
            row.NextAttemptAt = now.Add(RetryDelay(row.Attempts));
        }
        await db.SaveChangesAsync(cancellation);
        await tx.CommitAsync(cancellation);
        db.Entry(row).State = EntityState.Detached;
        return true;
    }

    private async Task<NotificationMessage?> Message(NotificationEmail row, DateTimeOffset now, CancellationToken cancellation)
    {
        if (row.Kind == "activation")
        {
            var valid = await db.Database.SqlQuery<bool>($"""
                SELECT EXISTS (SELECT 1 FROM "PurchaseActivationInvitations" i
                    JOIN "PurchaseOrders" o ON o."Id" = i."OrderId" WHERE i."Id" = {row.InvitationId}
                    AND i."InvalidatedAt" IS NULL AND i."UsedAt" IS NULL AND i."ExpiresAt" > {now}
                    AND o."Status" = 'confirmed') AS "Value"
                """).SingleAsync(cancellation);
            if (!valid) return null;
            var invite = JsonSerializer.Deserialize<NotificationOutbox.NotificationInvite>(
                NotificationOutbox.Protector(protection).Unprotect(row.ProtectedContent!))!;
            var originText = configuration["Notifications:PublicOrigin"] ?? (Auth.IsLocal(environment) ? "https://localhost:5173" : null);
            if (!Uri.TryCreate(originText, UriKind.Absolute, out var origin) || origin.Scheme != "https" ||
                origin.UserInfo.Length != 0 || origin.PathAndQuery != "/" || origin.Fragment.Length != 0 ||
                !invite.ActivationUrl.StartsWith("/#ativar=", StringComparison.Ordinal))
                throw new InvalidOperationException("Origem pública da ativação inválida.");
            return new(invite.Email, "Ative seu acesso ao Reconexão", $"Abra o convite para ativar seu acesso: {new Uri(origin, invite.ActivationUrl).AbsoluteUri}");
        }
        var end = await db.Set<LearningGrant>().Where(grant => grant.StudentId == row.StudentId &&
            grant.RevokedAt == null && grant.StartsAt <= now).MaxAsync(grant => (DateTimeOffset?)grant.EndsAt, cancellation);
        if (end is null || end != row.AccessEndsAt || ((row.Kind == "expired") != (end <= now))) return null;
        var email = await db.Users.Where(user => user.Id == row.StudentId && user.Role == "aluno")
            .Select(user => user.Email).SingleOrDefaultAsync(cancellation);
        if (string.IsNullOrEmpty(email)) return null;
        var date = NotificationOutbox.FormatDate(end.Value);
        var body = row.Kind == "expired" ? $"Seu acesso venceu em {date} (Brasília)." : $"Seu acesso vence em {date} (Brasília).";
        return new(email, "Vigência do seu acesso ao Reconexão", body + " Consulte a renovação na área Acesso da plataforma.");
    }
}

internal sealed class NotificationWorker(IServiceScopeFactory scopes, ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<NotificationService>().Run(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested && ex is not OutOfMemoryException)
            {
                logger.LogWarning("Fila de notificações indisponível. Nova tentativa no próximo ciclo.");
            }
        }
    }
}

internal static class NotificationEndpoints
{
    internal static void AddNotifications(this WebApplicationBuilder builder)
    {
        builder.Services.TryAddSingleton<INotificationDelivery, NotificationLocalDelivery>();
        builder.Services.AddScoped<NotificationService>();
        builder.Services.AddHostedService<NotificationWorker>();
    }

    internal static void MapNotifications(this WebApplication app)
    {
        var admin = LearningAccess.AdminGroup(app, "/api/admin/notifications");
        admin.MapGet("", async (FoundationDbContext db, INotificationDelivery delivery, CancellationToken cancellation) =>
        {
            var counts = await db.Set<NotificationEmail>().GroupBy(row => row.Status)
                .Select(group => new { status = group.Key, count = group.Count() }).ToListAsync(cancellation);
            var retries = await db.Set<NotificationEmail>().Where(row => row.Status == "retry")
                .OrderBy(row => row.NextAttemptAt).ThenBy(row => row.Id).Take(20)
                .Select(row => new { row.Id, row.Kind, row.Attempts, row.NextAttemptAt }).ToListAsync(cancellation);
            return Results.Ok(new { adapterAvailable = delivery.Available, counts, retries });
        });
        admin.MapPost("/process", async (NotificationService service, CancellationToken cancellation) =>
            Results.Ok(new { processed = await service.Run(cancellation) }));
        admin.MapPost("/retry", async (FoundationDbContext db, TimeProvider clock, NotificationService service,
            CancellationToken cancellation) =>
        {
            var now = clock.GetUtcNow();
            var rescheduled = await db.Set<NotificationEmail>().Where(row => row.Status == "retry" && row.NextAttemptAt > now)
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.NextAttemptAt, now), cancellation);
            return Results.Ok(new { rescheduled, processed = await service.Run(cancellation) });
        });
    }
}
