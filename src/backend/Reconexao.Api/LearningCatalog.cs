using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class CourseModule
{
    public Guid Id { get; set; }
    public int Level { get; set; }
    public required string Title { get; set; }
    public required string Description { get; set; }
    public int Position { get; set; }
    public bool Published { get; set; }
}

public sealed class CourseLesson
{
    public Guid Id { get; set; }
    public Guid ModuleId { get; set; }
    public CourseModule Module { get; set; } = null!;
    public required string Title { get; set; }
    public required string Description { get; set; }
    public int Position { get; set; }
    public bool Published { get; set; }
    public bool Archived { get; set; }
}

public sealed class CourseMaterial
{
    public Guid Id { get; set; }
    public Guid ModuleId { get; set; }
    public CourseModule Module { get; set; } = null!;
    public required string Title { get; set; }
    public bool Ebook { get; set; }
    public bool Published { get; set; }
}

internal static class LearningCatalog
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<CourseModule>(entity =>
        {
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_CourseModule_Level", "\"Level\" IN (1, 2)");
                table.HasCheckConstraint("CK_CourseModule_Position", "\"Position\" >= 0");
            });
            entity.Property(module => module.Title).HasMaxLength(180);
            entity.Property(module => module.Description).HasMaxLength(4000);
            entity.HasIndex(module => new { module.Level, module.Position });
        });
        model.Entity<CourseLesson>(entity =>
        {
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_CourseLesson_Position", "\"Position\" >= 0");
                table.HasCheckConstraint("CK_CourseLesson_Archive", "NOT (\"Published\" AND \"Archived\")");
            });
            entity.Property(lesson => lesson.Title).HasMaxLength(180);
            entity.Property(lesson => lesson.Description).HasMaxLength(4000);
            entity.HasOne(lesson => lesson.Module).WithMany().HasForeignKey(lesson => lesson.ModuleId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(lesson => new { lesson.ModuleId, lesson.Position });
        });
        model.Entity<CourseMaterial>(entity =>
        {
            entity.Property(material => material.Title).HasMaxLength(180);
            entity.HasOne(material => material.Module).WithMany().HasForeignKey(material => material.ModuleId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void MapLearningCatalog(this WebApplication app)
    {
        var admin = LearningAccess.AdminGroup(app, "/api/admin/catalog");
        admin.MapGet("", (FoundationDbContext db, IHostEnvironment environment, IConfiguration config, CancellationToken cancellation) =>
            List(db, null, null, default, environment.IsDevelopment(), cancellation,
                Auth.IsLocal(environment) && Path.IsPathFullyQualified(config["Learning:PrivateMaterialsPath"] ?? "")));
        admin.MapPost("/modules", SaveModule);
        admin.MapPost("/lessons", SaveLesson);
        admin.MapPost("/materials", SaveMaterial);
        if (Auth.IsLocal(app.Environment)) admin.MapPost("/materials/{id:guid}/file", UploadMaterial);
        var student = LearningAccess.StudentGroup(app, "/api/student/catalog");
        student.MapGet("", StudentCatalog);
        student.MapGet("/materials/{id:guid}/download", Download);
    }

    private static async Task<IResult> StudentCatalog(ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock, IHostEnvironment environment,
        CancellationToken cancellation)
    {
        var now = clock.GetUtcNow();
        var student = LearningAccess.UserId(user);
        var level = await LearningAccess.HighestLevel(db, student, now, cancellation);
        return level == 0 ? Results.Json(new { status = "access_required" }, statusCode: 403)
            : await List(db, level, student, now, environment.IsDevelopment(), cancellation);
    }

    private static async Task<IResult> List(FoundationDbContext db, int? studentLevel, string? student, DateTimeOffset now,
        bool localVideoEnabled, CancellationToken cancellation, bool materialUploadEnabled = false)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, cancellation);
        var modulesQuery = db.Set<CourseModule>().AsNoTracking();
        var lessonsQuery = db.Set<CourseLesson>().AsNoTracking();
        var materialsQuery = db.Set<CourseMaterial>().AsNoTracking();
        var videos = localVideoEnabled ? db.Set<LearningVideo>().AsNoTracking() : db.Set<LearningVideo>().Where(_ => false);
        if (studentLevel is int level)
        {
            modulesQuery = modulesQuery.Where(module => module.Published && module.Level <= level);
            lessonsQuery = lessonsQuery.Where(lesson => lesson.Published && !lesson.Archived && lesson.Module.Published && lesson.Module.Level <= level);
            materialsQuery = materialsQuery.Where(material => material.Published && material.Module.Published && material.Module.Level <= level);
            if (localVideoEnabled) videos = LearningVideos.Available(db, student!, level, now);
        }
        var modules = await modulesQuery.OrderBy(module => module.Level).ThenBy(module => module.Position).ThenBy(module => module.Id)
            .Select(module => new { module.Id, module.Level, module.Title, module.Description, module.Position, module.Published })
            .ToListAsync(cancellation);
        var lessons = await lessonsQuery.OrderBy(lesson => lesson.Position).ThenBy(lesson => lesson.Id)
            .Select(lesson => new { lesson.Id, lesson.ModuleId, lesson.Title, lesson.Description, lesson.Position, lesson.Published, lesson.Archived,
                videoId = videos.Where(video => video.LessonId == lesson.Id).Select(video => (Guid?)video.Id).FirstOrDefault() })
            .ToListAsync(cancellation);
        var materials = await materialsQuery.OrderBy(material => material.Title).ThenBy(material => material.Id)
            .Select(material => new { material.Id, material.ModuleId, material.Title, material.Ebook, material.Published })
            .ToListAsync(cancellation);
        var exercises = await ExercisePlacement.Visible(db, studentLevel)
            .OrderBy(form => form.ActivityId)
            .Select(form => new { registrationId = form.Id, form.ActivityId, form.ModuleId, form.LessonId,
                completed = db.Set<GoogleActivityCompletion>().Any(done => done.UserId == student && done.ActivityId == form.ActivityId) })
            .ToListAsync(cancellation);
        var nativeRows = await db.Set<NativeFormVersion>().AsNoTracking()
            .Where(form => form.Kind == "common" && form.Status == "published" && (form.ModuleId != null || form.LessonId != null) &&
                (form.OpensAt == null || form.OpensAt <= now) && (form.ClosesAt == null || form.ClosesAt > now) &&
                !db.Set<NativeFormVersion>().Any(other => other.ActivityId == form.ActivityId && other.Status == "published" && other.Version > form.Version) &&
                (studentLevel == null || db.Set<CourseModule>().Any(module => module.Id == form.ModuleId && module.Published && module.Level <= studentLevel) ||
                 db.Set<CourseLesson>().Any(lesson => lesson.Id == form.LessonId && lesson.Published && !lesson.Archived && lesson.Module.Published && lesson.Module.Level <= studentLevel)))
            .OrderBy(form => form.ActivityId).Select(form => new { form.Id, form.ActivityId, form.ModuleId, form.LessonId,
                completed = db.Set<GoogleActivityCompletion>().Any(done => done.UserId == student && done.ActivityId == form.ActivityId) })
            .ToListAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { modules, lessons, materials, exercises, nativeExercises = nativeRows, localVideoEnabled, materialUploadEnabled });
    }

    internal sealed record ModuleInput(Guid? Id, int Level, string? Title, string? Description, int Position, bool Published);
    internal sealed record LessonInput(Guid? Id, Guid ModuleId, string? Title, string? Description, int Position, bool Published, bool Archived);
    internal sealed record MaterialInput(Guid? Id, Guid ModuleId, string? Title, bool Ebook, bool Published);

    private static async Task<IResult> SaveModule(ModuleInput input, FoundationDbContext db, CancellationToken cancellation)
    {
        var title = input.Title?.Trim();
        var description = input.Description?.Trim() ?? "";
        if (input.Level is not (1 or 2) || input.Position < 0 || title is null || title.Length is < 1 or > 180 || description.Length > 4000)
            return Results.BadRequest(new { status = "invalid_module" });
        var module = input.Id is Guid id ? await db.Set<CourseModule>().FindAsync([id], cancellation)
            : new CourseModule { Id = Guid.NewGuid(), Title = title, Description = description };
        if (module is null) return Results.NotFound();
        module.Level = input.Level;
        module.Title = title;
        module.Description = description;
        module.Position = input.Position;
        module.Published = input.Published;
        if (input.Id is null) db.Add(module);
        await db.SaveChangesAsync(cancellation);
        return Results.Ok(new { module.Id });
    }

    private static async Task<IResult> SaveLesson(LessonInput input, FoundationDbContext db, CancellationToken cancellation)
    {
        var title = input.Title?.Trim();
        var description = input.Description?.Trim() ?? "";
        if (input.Position < 0 || title is null || title.Length is < 1 or > 180 || description.Length > 4000 || input.Published && input.Archived)
            return Results.BadRequest(new { status = "invalid_lesson" });
        if (!await db.Set<CourseModule>().AnyAsync(module => module.Id == input.ModuleId, cancellation)) return Results.NotFound();
        var lesson = input.Id is Guid id ? await db.Set<CourseLesson>().FindAsync([id], cancellation)
            : new CourseLesson { Id = Guid.NewGuid(), Title = title, Description = description };
        if (lesson is null) return Results.NotFound();
        lesson.ModuleId = input.ModuleId;
        lesson.Title = title;
        lesson.Description = description;
        lesson.Position = input.Position;
        lesson.Published = input.Published;
        lesson.Archived = input.Archived;
        if (input.Id is null) db.Add(lesson);
        await db.SaveChangesAsync(cancellation);
        return Results.Ok(new { lesson.Id });
    }

    private static async Task<IResult> SaveMaterial(MaterialInput input, FoundationDbContext db, IConfiguration config,
        CancellationToken cancellation)
    {
        var title = input.Title?.Trim();
        if (title is null || title.Length is < 1 or > 180) return Results.BadRequest(new { status = "invalid_material" });
        if (!await db.Set<CourseModule>().AnyAsync(module => module.Id == input.ModuleId, cancellation)) return Results.NotFound();
        var material = input.Id is Guid id ? await db.Set<CourseMaterial>().FindAsync([id], cancellation)
            : new CourseMaterial { Id = Guid.NewGuid(), Title = title };
        if (material is null) return Results.NotFound();
        if (input.Published && MaterialPath(config, material.Id) is null) return Results.Conflict(new { status = "file_not_available" });
        material.ModuleId = input.ModuleId;
        material.Title = title;
        material.Ebook = input.Ebook;
        material.Published = input.Published;
        if (input.Id is null) db.Add(material);
        await db.SaveChangesAsync(cancellation);
        return Results.Ok(new { material.Id });
    }

    private static async Task<IResult> UploadMaterial(Guid id, HttpRequest request, FoundationDbContext db,
        IConfiguration config, CancellationToken cancellation)
    {
        var directory = config["Learning:PrivateMaterialsPath"];
        if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathFullyQualified(directory))
            return Results.Json(new { status = "private_storage_unavailable" }, statusCode: 503);
        if (request.ContentType != "application/pdf") return Results.StatusCode(415);
        var limit = request.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>()?.MaxRequestBodySize;
        limit = config.GetValue<long?>("Learning:MaterialUploadLimitBytes") ?? limit;
        if (limit is null or <= 0) return Results.Json(new { status = "upload_limit_unavailable" }, statusCode: 503);
        if (request.ContentLength > limit) return Results.StatusCode(413);
        if (!await db.Set<CourseMaterial>().AnyAsync(item => item.Id == id, cancellation)) return Results.NotFound();
        Directory.CreateDirectory(directory);
        var temporary = Path.Combine(directory, $"{Guid.NewGuid():N}.upload");
        try
        {
            await using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
                81920, FileOptions.Asynchronous))
            {
                var buffer = new byte[81920];
                int read;
                while ((read = await request.Body.ReadAsync(buffer, cancellation)) > 0)
                {
                    if (file.Length > limit.Value - read) return Results.StatusCode(413);
                    await file.WriteAsync(buffer.AsMemory(0, read), cancellation);
                }
                if (request.ContentLength.HasValue && request.ContentLength != file.Length)
                    return Results.BadRequest(new { status = "incomplete_upload" });
                if (file.Length < 10) return Results.BadRequest(new { status = "invalid_pdf" });
                file.Position = 0;
                await file.ReadExactlyAsync(buffer.AsMemory(0, 5), cancellation);
                if (!buffer.AsSpan(0, 5).SequenceEqual("%PDF-"u8)) return Results.BadRequest(new { status = "invalid_pdf" });
                var tail = (int)Math.Min(1024, file.Length);
                file.Seek(-tail, SeekOrigin.End);
                await file.ReadExactlyAsync(buffer.AsMemory(0, tail), cancellation);
                if (!System.Text.Encoding.ASCII.GetString(buffer, 0, tail).TrimEnd().EndsWith("%%EOF", StringComparison.Ordinal))
                    return Results.BadRequest(new { status = "invalid_pdf" });
            }
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            var material = await db.Set<CourseMaterial>().FromSqlInterpolated($"""
                SELECT * FROM "CourseMaterial" WHERE "Id" = {id} FOR UPDATE
                """).SingleOrDefaultAsync(cancellation);
            if (material is null) return Results.NotFound();
            if (material.Published) return Results.Conflict(new { status = "material_published" });
            File.Move(temporary, Path.Combine(directory, $"{id:N}.pdf"), overwrite: true);
            await transaction.CommitAsync(cancellation);
            return Results.Ok(new { saved = true });
        }
        finally { File.Delete(temporary); }
    }

    private static string? MaterialPath(IConfiguration config, Guid id)
    {
        var directory = config["Learning:PrivateMaterialsPath"];
        if (!Path.IsPathFullyQualified(directory ?? "")) return null;
        var path = Path.Combine(directory!, $"{id:N}.pdf");
        return File.Exists(path) ? path : null;
    }

    private static async Task<IResult> Download(Guid id, ClaimsPrincipal user, FoundationDbContext db, IConfiguration config,
        TimeProvider clock, CancellationToken cancellation)
    {
        var level = await LearningAccess.HighestLevel(db, LearningAccess.UserId(user), clock.GetUtcNow(), cancellation);
        if (level == 0) return Results.Forbid();
        var available = await db.Set<CourseMaterial>().AnyAsync(material => material.Id == id && material.Published &&
            material.Module.Published && material.Module.Level <= level, cancellation);
        if (!available) return Results.NotFound();
        var path = MaterialPath(config, id);
        return path is null ? Results.NotFound() : Results.File(path, "application/pdf", $"material-{id:N}.pdf");
    }
}
