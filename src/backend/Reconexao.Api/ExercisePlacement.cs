using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

internal static class ExercisePlacement
{
    internal static IQueryable<GoogleFormRegistration> Visible(FoundationDbContext db, int? level) =>
        db.Set<GoogleFormRegistration>().Where(form => form.Kind == "common" && form.Status == "active" &&
            !db.Set<GoogleFormRegistration>().Any(other => other.Status == "active" &&
                other.ActivityId == form.ActivityId && other.Version > form.Version) &&
            (level == null && (form.ModuleId != null || form.LessonId != null) ||
             db.Set<CourseModule>().Any(module => module.Id == form.ModuleId && module.Level <= level && module.Published) ||
             db.Set<CourseLesson>().Any(lesson => lesson.Id == form.LessonId && lesson.Published && !lesson.Archived &&
                 lesson.Module.Published && lesson.Module.Level <= level)));

    internal static Task<bool> EligibleAt(FoundationDbContext db, GoogleFormRegistration form, string student,
        DateTimeOffset submitted, CancellationToken cancellation) => db.Database.SqlQuery<bool>($"""
        SELECT EXISTS (
            SELECT 1 FROM (SELECT 1) anchor
            LEFT JOIN LATERAL (
                SELECT "ModuleId", "Published" FROM "CatalogVisibilityHistory"
                WHERE "Kind" = 'lesson' AND "ItemId" = {form.LessonId} AND "Since" <= {submitted}
                ORDER BY "Since" DESC, "Id" DESC LIMIT 1
            ) lesson ON true
            CROSS JOIN LATERAL (
                SELECT "Level", "Published" FROM "CatalogVisibilityHistory"
                WHERE "Kind" = 'module' AND "ItemId" = COALESCE({form.ModuleId}, lesson."ModuleId") AND "Since" <= {submitted}
                ORDER BY "Since" DESC, "Id" DESC LIMIT 1
            ) module
            WHERE ({form.ModuleId}::uuid IS NOT NULL OR lesson."Published") AND module."Published" AND
                (module."Level" = 1 OR (SELECT COALESCE(SUM("Points"), 0) FROM "PointAwards"
                    WHERE "UserId" = {student} AND "GrantedAt" <= {submitted}) >= {Points.ProgressionTarget})
        ) AS "Value"
        """).SingleAsync(cancellation);
}
