using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class LegacyAuthorizationAttempt
{
    public Guid Id { get; set; }
    public required string StateHash { get; set; }
    public required string CorrelationHash { get; set; }
    public required string UserId { get; set; }
    public required string SessionHash { get; set; }
    public required string Purpose { get; set; }
    public required string Status { get; set; }
    public required string ProtectedData { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

public sealed class LegacyIdentityLink
{
    public required string UserId { get; set; }
    public required string Issuer { get; set; }
    public required string Subject { get; set; }
    public required string Email { get; set; }
    public DateTimeOffset LinkedAt { get; set; }
}

public sealed class LegacyOwnerAuthorization
{
    public int Id { get; set; }
    public required string Subject { get; set; }
    public required string ProtectedTokens { get; set; }
    public required string Status { get; set; }
    public required string AuthorizedBy { get; set; }
    public DateTimeOffset AuthorizedAt { get; set; }
}

public sealed class LegacyFormVersion
{
    public Guid? ModuleId { get; set; }
    public Guid? LessonId { get; set; }
    public Guid Id { get; set; }
    public required string FormId { get; set; }
    public required string ActivityId { get; set; }
    public int Version { get; set; }
    public required string Kind { get; set; }
    public DateOnly? DayDate { get; set; }
    public required string Snapshot { get; set; }
    public required string SnapshotHash { get; set; }
    public required string Status { get; set; }
    public required string RegisteredBy { get; set; }
    public DateTimeOffset RegisteredAt { get; set; }
    public DateTimeOffset? Watermark { get; set; }
    public DateTimeOffset? LastCompleteScanAt { get; set; }
    public DateTimeOffset? LastSyncAt { get; set; }
    public DateTimeOffset NextSyncAt { get; set; }
    public string? LastError { get; set; }
}

public sealed class LegacyImportedResponse
{
    public long Id { get; set; }
    public Guid RegistrationId { get; set; }
    public LegacyFormVersion Registration { get; set; } = null!;
    public required string ResponseId { get; set; }
    public required string ContentHash { get; set; }
    public required string ProtectedResponse { get; set; }
    public string? AssociatedUserId { get; set; }
    public required string State { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}

public sealed class LegacyResponseRevision
{
    public long Id { get; set; }
    public long ResponseId { get; set; }
    public LegacyImportedResponse Response { get; set; } = null!;
    public required string ContentHash { get; set; }
    public required string ProtectedResponse { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset ObservedAt { get; set; }
}

public sealed class LegacyActivityAudit
{
    public long Id { get; set; }
    public required string Event { get; set; }
    public string? ActorId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ActivityDefinition
{
    public required string ActivityId { get; set; }
    public required string Kind { get; set; }
}

public sealed class ActivityCompletion
{
    public long Id { get; set; }
    public required string UserId { get; set; }
    public required string ActivityId { get; set; }
    public required string Kind { get; set; }
    public Guid? RegistrationId { get; set; }
    public long? RevisionId { get; set; }
    public Guid? NativeSubmissionId { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public DateTimeOffset AcceptedAt { get; set; }
}

public static class ActivityModelConfiguration
{
    public static void ConfigureActivities(this ModelBuilder model)
    {
        model.Entity<LegacyAuthorizationAttempt>(e =>
        {
            e.ToTable("GoogleAttempt");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.StateHash).IsUnique();
            e.HasIndex(x => x.ExpiresAt);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LegacyIdentityLink>(e =>
        {
            e.ToTable("GoogleIdentityLink");
            e.HasKey(x => x.UserId);
            e.HasIndex(x => new { x.Issuer, x.Subject }).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LegacyOwnerAuthorization>(e =>
        {
            e.ToTable("GoogleOwnerAuthorization");
            e.HasKey(x => x.Id);
            e.ToTable(t => t.HasCheckConstraint("CK_GoogleOwner_Single", "\"Id\" = 1"));
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.AuthorizedBy).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LegacyFormVersion>(e =>
        {
            e.ToTable("GoogleFormRegistration");
            e.HasOne<CourseModule>().WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Form_CatalogPlacement",
                "(\"ModuleId\" IS NULL AND \"LessonId\" IS NULL) OR (\"Kind\" = 'common' AND num_nonnulls(\"ModuleId\", \"LessonId\") = 1)"));
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.FormId).IsUnique();
            e.HasIndex(x => new { x.ActivityId, x.Version }).IsUnique();
            e.HasIndex(x => x.NextSyncAt);
            e.ToTable(t => t.HasCheckConstraint("CK_GoogleForm_Version", "\"Version\" > 0"));
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.RegisteredBy).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LegacyImportedResponse>(e =>
        {
            e.ToTable("GoogleImportedResponse");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.RegistrationId, x.ResponseId }).IsUnique();
            e.HasOne(x => x.Registration).WithMany().HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.AssociatedUserId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LegacyResponseRevision>(e =>
        {
            e.ToTable("GoogleResponseRevision");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.ResponseId, x.SubmittedAt, x.ContentHash }).IsUnique();
            e.HasOne(x => x.Response).WithMany().HasForeignKey(x => x.ResponseId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LegacyActivityAudit>(e =>
        {
            e.ToTable("GoogleAuditEvent");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.CreatedAt);
        });
        model.Entity<ActivityDefinition>(e =>
        {
            e.ToTable("GoogleActivityDefinition");
            e.HasKey(x => x.ActivityId);
            e.HasAlternateKey(x => new { x.ActivityId, x.Kind });
            e.HasIndex(x => x.Kind).IsUnique().HasFilter("\"Kind\" = 'initial'");
            e.ToTable(t => t.HasCheckConstraint("CK_GoogleActivity_Kind", "\"Kind\" IN ('proof', 'common', 'day', 'initial', 'followup', 'threefm')"));
        });
        model.Entity<ActivityCompletion>(e =>
        {
            e.ToTable("GoogleActivityCompletion");
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.UserId, x.ActivityId }).IsUnique();
            e.HasIndex(x => x.RevisionId).IsUnique();
            e.HasIndex(x => x.NativeSubmissionId).IsUnique();
            e.HasOne<NativeSubmission>().WithOne().HasForeignKey<ActivityCompletion>(x => x.NativeSubmissionId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Completion_Source", "(\"RegistrationId\" IS NOT NULL AND \"RevisionId\" IS NOT NULL AND \"NativeSubmissionId\" IS NULL) OR (\"RegistrationId\" IS NULL AND \"RevisionId\" IS NULL AND \"NativeSubmissionId\" IS NOT NULL)"));
            e.HasIndex(x => new { x.UserId, x.Kind });
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ActivityDefinition>().WithMany().HasForeignKey(x => new { x.ActivityId, x.Kind }).HasPrincipalKey(x => new { x.ActivityId, x.Kind }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<LegacyFormVersion>().WithMany().HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<LegacyResponseRevision>().WithMany().HasForeignKey(x => x.RevisionId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_GoogleCompletion_Kind", "\"Kind\" IN ('common', 'day', 'initial', 'followup', 'threefm')"));
        });
    }
}
