using System.Globalization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class NotificationEmail
{
    public Guid Id { get; set; }
    public required string Kind { get; set; }
    public required string Status { get; set; }
    public Guid? InvitationId { get; set; }
    public string? StudentId { get; set; }
    public DateTimeOffset? AccessEndsAt { get; set; }
    public string? ProtectedContent { get; set; }
    public DateTimeOffset QueuedAt { get; set; }
    public DateTimeOffset NextAttemptAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

internal static class NotificationOutbox
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<NotificationEmail>(entity =>
        {
            entity.ToTable("NotificationEmails", table =>
            {
                table.HasCheckConstraint("CK_NotificationEmail_Source", """
                    ("Kind" = 'activation' AND "InvitationId" IS NOT NULL AND "StudentId" IS NULL AND "AccessEndsAt" IS NULL)
                    OR ("Kind" IN ('expires_soon', 'expired') AND "InvitationId" IS NULL AND "StudentId" IS NOT NULL AND "AccessEndsAt" IS NOT NULL)
                    """);
                table.HasCheckConstraint("CK_NotificationEmail_State", """
                    "Attempts" >= 0 AND ("Status" IN ('pending', 'retry') AND "CompletedAt" IS NULL
                    OR "Status" IN ('delivered', 'captured_local', 'cancelled') AND "CompletedAt" IS NOT NULL)
                    """);
            });
            entity.Property(item => item.Id).ValueGeneratedNever();
            entity.Property(item => item.Kind).HasMaxLength(20);
            entity.Property(item => item.Status).HasMaxLength(20);
            entity.HasIndex(item => item.InvitationId).IsUnique();
            entity.HasIndex(item => new { item.StudentId, item.AccessEndsAt, item.Kind }).IsUnique();
            entity.HasIndex(item => new { item.Status, item.NextAttemptAt });
        });
    }

    internal static IDataProtector Protector(IDataProtectionProvider protection) =>
        protection.CreateProtector("Reconexao.NotificationEmail.v1");

    internal static Task EnqueueActivation(FoundationDbContext db, IDataProtectionProvider protection,
        Guid invitationId, string email, string activationUrl, DateTimeOffset now, CancellationToken cancellation)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A emissão do convite exige transação.");
        var payload = Protector(protection).Protect(System.Text.Json.JsonSerializer.Serialize(new NotificationInvite(email, activationUrl)));
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "NotificationEmails" ("Id","InvitationId","Kind","Status","ProtectedContent","QueuedAt","NextAttemptAt","Attempts")
            VALUES ({Guid.NewGuid()},{invitationId},'activation','pending',{payload},{now},{now},0)
            ON CONFLICT ("InvitationId") DO NOTHING
            """, cancellation);
    }

    internal static Task<int> Collect(FoundationDbContext db, DateTimeOffset now, CancellationToken cancellation) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            WITH effective AS (
                SELECT DISTINCT ON (g."StudentId") g."Id",g."StudentId",g."EndsAt"
                FROM "LearningGrants" g
                WHERE g."RevokedAt" IS NULL AND g."StartsAt" <= {now}
                ORDER BY g."StudentId",g."EndsAt" DESC,g."Id"
            )
            INSERT INTO "NotificationEmails" ("Id","StudentId","AccessEndsAt","Kind","Status","QueuedAt","NextAttemptAt","Attempts")
            SELECT gen_random_uuid(),g."StudentId",g."EndsAt",s."Kind",'pending',{now},{now},0
            FROM effective g JOIN "AccessNoticeSchedule" s ON s."GrantId" = g."Id"
            WHERE s."DueAt" <= {now} AND (s."Kind" = 'expired' OR g."EndsAt" > {now})
              AND NOT EXISTS (SELECT 1 FROM "NotificationEmails" n WHERE n."StudentId" = g."StudentId"
                AND n."AccessEndsAt" = g."EndsAt" AND n."Kind" = s."Kind" AND n."Status" <> 'cancelled')
            ORDER BY s."DueAt",g."StudentId" LIMIT 100
            ON CONFLICT ("StudentId","AccessEndsAt","Kind") DO UPDATE
              SET "Status" = 'pending',"CompletedAt" = NULL,"NextAttemptAt" = EXCLUDED."NextAttemptAt"
              WHERE "NotificationEmails"."Status" = 'cancelled'
            """, cancellation);

    internal sealed record NotificationInvite(string Email, string ActivationUrl);

    internal static string FormatDate(DateTimeOffset end) => TimeZoneInfo.ConvertTime(end,
        TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo")).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
}
