using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed record NativeOption(string Id, string Label, int? Value = null);
public sealed record NativeQuestion(string Id, string Title, string Type, bool Required, IReadOnlyList<NativeOption> Options,
    decimal? Min = null, decimal? Max = null, string? Dimension = null, string? Pillar = null, decimal Weight = 1, bool Reverse = false);
public sealed record NativeContent(string Title, string Description, bool Synthetic, IReadOnlyList<NativeQuestion> Questions,
    IReadOnlyList<ThreeFmDimension>? Dimensions = null, IReadOnlyList<ThreeFmFeedback>? Feedbacks = null);
public sealed record NativeFormInput(string ActivityId, string Kind, NativeContent Content, int Revision = 0,
    DateOnly? DayDate = null, Guid? ModuleId = null, Guid? LessonId = null, DateTimeOffset? OpensAt = null, DateTimeOffset? ClosesAt = null);
public sealed record NativeAnswerInput(int Revision, Dictionary<string, string[]> Answers);
public sealed class NativeFormVersion
{
    public Guid Id { get; set; }
    public required string ActivityId { get; set; }
    public required string Kind { get; set; }
    public int Version { get; set; }
    public int Revision { get; set; }
    public required string Status { get; set; }
    public required string Content { get; set; }
    public DateOnly? DayDate { get; set; }
    public Guid? ModuleId { get; set; }
    public Guid? LessonId { get; set; }
    public DateTimeOffset? OpensAt { get; set; }
    public DateTimeOffset? ClosesAt { get; set; }
    public required string CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
public sealed class NativeSubmission
{
    public Guid Id { get; set; }
    public Guid FormVersionId { get; set; }
    public required string UserId { get; set; }
    public required string ProtectedAnswers { get; set; }
    public string? ProtectedResult { get; set; }
    public int Revision { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
public sealed class NativeFormAudit
{
    public long Id { get; set; }
    public Guid FormVersionId { get; set; }
    public required string ActorId { get; set; }
    public required string Action { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
public static class NativeFormsModel
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { MaxDepth = 24 };
    internal static NativeContent Content(NativeFormVersion form) => JsonSerializer.Deserialize<NativeContent>(form.Content, Json)!;
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<NativeFormVersion>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ActivityId).HasMaxLength(100);
            e.Property(x => x.Kind).HasMaxLength(16);
            e.Property(x => x.Status).HasMaxLength(16);
            e.Property(x => x.Revision).IsConcurrencyToken();
            e.HasIndex(x => new { x.ActivityId, x.Version }).IsUnique();
            e.HasOne<GoogleActivityDefinition>().WithMany().HasForeignKey(x => new { x.ActivityId, x.Kind }).HasPrincipalKey(x => new { x.ActivityId, x.Kind }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CourseModule>().WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<CourseLesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_NativeForm_State", "\"Status\" IN ('draft','published','archived') AND \"Version\" > 0 AND \"Revision\" > 0");
                t.HasCheckConstraint("CK_NativeForm_Day", "(\"Kind\" = 'day') = (\"DayDate\" IS NOT NULL)");
                t.HasCheckConstraint("CK_NativeForm_Placement", "num_nonnulls(\"ModuleId\",\"LessonId\") <= 1 AND (\"Kind\" = 'common' OR num_nonnulls(\"ModuleId\",\"LessonId\") = 0)");
                t.HasCheckConstraint("CK_NativeForm_Window", "\"OpensAt\" IS NULL OR \"ClosesAt\" IS NULL OR \"OpensAt\" < \"ClosesAt\"");
            });
        });
        model.Entity<NativeSubmission>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Revision).IsConcurrencyToken();
            e.HasIndex(x => new { x.UserId, x.FormVersionId }).IsUnique();
            e.HasOne<NativeFormVersion>().WithMany().HasForeignKey(x => x.FormVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<NativeFormAudit>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).HasMaxLength(32);
            e.HasIndex(x => new { x.FormVersionId, x.CreatedAt });
            e.HasOne<NativeFormVersion>().WithMany().HasForeignKey(x => x.FormVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
