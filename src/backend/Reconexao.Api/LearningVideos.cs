using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class LearningVideo
{
    public Guid Id { get; set; }
    public Guid? LessonId { get; set; }
    public Guid? MeetingId { get; set; }
    public int DurationMs { get; set; }
    public DateTimeOffset? AvailableFrom { get; set; }
    public DateTimeOffset? AvailableUntil { get; set; }
}

public sealed class VideoView
{
    public Guid VideoId { get; set; }
    public required string StudentId { get; set; }
    public Guid PlaybackId { get; set; }
    public int Sequence { get; set; }
    public int PositionMs { get; set; }
    public DateTimeOffset ObservedAt { get; set; }
    public bool Playing { get; set; }
    public required string Intervals { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

internal static class LearningVideos
{
    internal sealed record Segment(int Start, int End);
    internal sealed record VideoInput(Guid? LessonId, Guid? MeetingId, int DurationMs, DateTimeOffset? AvailableFrom, DateTimeOffset? AvailableUntil);
    internal sealed record Observation(Guid PlaybackId, int Sequence, int PositionMs, bool Playing, bool Discontinuity);

    internal static void Configure(ModelBuilder model)
    {
        model.Entity<LearningVideo>(entity =>
        {
            entity.ToTable("LearningVideos", table =>
            {
                table.HasCheckConstraint("CK_LearningVideo_Source", "(\"LessonId\" IS NULL) <> (\"MeetingId\" IS NULL)");
                table.HasCheckConstraint("CK_LearningVideo_Duration", "\"DurationMs\" > 0");
                table.HasCheckConstraint("CK_LearningVideo_Window", "\"AvailableFrom\" IS NULL OR \"AvailableUntil\" IS NULL OR \"AvailableFrom\" < \"AvailableUntil\"");
            });
            entity.HasOne<CourseLesson>().WithOne().HasForeignKey<LearningVideo>(video => video.LessonId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<LearningMeeting>().WithOne().HasForeignKey<LearningVideo>(video => video.MeetingId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<VideoView>(entity =>
        {
            entity.ToTable("VideoViews");
            entity.HasKey(view => new { view.VideoId, view.StudentId });
            entity.HasOne<LearningVideo>().WithMany().HasForeignKey(view => view.VideoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(view => view.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(view => view.Intervals).HasColumnType("jsonb");
        });
    }

    internal static void MapLearningVideos(this WebApplication app)
    {
        var admin = LearningAccess.AdminGroup(app, "/api/admin/videos");
        admin.MapPost("", Add);
        if (app.Environment.IsDevelopment())
        {
            admin.MapPost("/{id:guid}/availability", UpdateAvailability);
            admin.MapPost("/{id:guid}/file", UploadVideo);
        }
        var student = LearningAccess.StudentGroup(app, "/api/student/videos").AddEndpointFilter(LearningAccess.VerifyCsrf);
        student.MapGet("/{id:guid}", Metadata);
        student.MapGet("/{id:guid}/media", Media);
        student.MapPost("/{id:guid}/playback", Start);
        student.MapPost("/{id:guid}/observe", Observe);
    }

    internal sealed record AvailabilityInput(DateTimeOffset? AvailableFrom, DateTimeOffset? AvailableUntil);
    private static async Task<IResult> UploadVideo(Guid id, HttpRequest request, FoundationDbContext db,
        IConfiguration config, CancellationToken cancellation)
    {
        if (!string.Equals(request.ContentType, "video/mp4", StringComparison.OrdinalIgnoreCase))
            return Results.StatusCode(415);
        var root = config["Learning:PrivateVideosPath"];
        var limit = config.GetValue<long>("Learning:VideoUploadLimitBytes", 256L * 1024 * 1024);
        if (!Path.IsPathFullyQualified(root ?? "") || limit < 16) return Results.StatusCode(503);
        if (request.ContentLength > limit) return Results.StatusCode(413);
        if (!await db.Set<LearningVideo>().AnyAsync(video => video.Id == id, cancellation)) return Results.NotFound();
        var bodyLimit = request.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
        if (bodyLimit is { IsReadOnly: false }) bodyLimit.MaxRequestBodySize = limit;
        return await StoreVideo(root!, id, request.Body, limit, cancellation, request.ContentLength);
    }

    internal static async Task<IResult> StoreVideo(string root, Guid id, Stream input, long limit, CancellationToken cancellation,
        long? expectedLength = null)
    {
        Directory.CreateDirectory(root);
        var target = Path.Combine(root, $"{id:N}.mp4");
        if (File.Exists(target)) return Results.Conflict(new { status = "video_file_exists" });
        var temporary = Path.Combine(root, $"{Guid.NewGuid():N}.upload");
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, true))
            {
                var buffer = new byte[81920];
                int count;
                while ((count = await input.ReadAsync(buffer, cancellation)) > 0)
                {
                    if (count > limit - output.Length) return Results.StatusCode(413);
                    await output.WriteAsync(buffer.AsMemory(0, count), cancellation);
                }
                if (expectedLength.HasValue && expectedLength != output.Length)
                    return Results.BadRequest(new { status = "incomplete_upload" });
                if (output.Length < 16) return Results.BadRequest(new { status = "invalid_mp4" });
                output.Position = 0;
                await output.ReadExactlyAsync(buffer.AsMemory(0, 16), cancellation);
                var boxLength = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(buffer);
                if (!buffer.AsSpan(4, 4).SequenceEqual("ftyp"u8) || boxLength < 16 || boxLength > output.Length)
                    return Results.BadRequest(new { status = "invalid_mp4" });
            }
            cancellation.ThrowIfCancellationRequested();
            try { File.Move(temporary, target, false); }
            catch (IOException) when (File.Exists(target)) { return Results.Conflict(new { status = "video_file_exists" }); }
            return Results.NoContent();
        }
        finally { File.Delete(temporary); }
    }

    private static async Task<IResult> UpdateAvailability(Guid id, AvailabilityInput input, FoundationDbContext db, CancellationToken cancellation)
    {
        var from = input.AvailableFrom?.ToUniversalTime();
        var until = input.AvailableUntil?.ToUniversalTime();
        if (from >= until) return Results.BadRequest(new { status = "invalid_video_window" });
        var changed = await db.Set<LearningVideo>().Where(row => row.Id == id && row.MeetingId != null)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.AvailableFrom, from)
                .SetProperty(row => row.AvailableUntil, until), cancellation);
        return changed == 1 ? Results.Ok(new { availableFrom = from, availableUntil = until }) : Results.NotFound();
    }

    private static string? MediaPath(IHostEnvironment environment, IConfiguration config, Guid id)
    {
        if (!environment.IsDevelopment()) return null;
        var root = config["Learning:PrivateVideosPath"];
        if (!Path.IsPathFullyQualified(root ?? "")) return null;
        var file = Path.Combine(root!, $"{id:N}.mp4");
        return File.Exists(file) ? file : null;
    }

    private static async Task<IResult> Add(VideoInput input, FoundationDbContext db, IHostEnvironment environment,
        CancellationToken cancellation)
    {
        if (!environment.IsDevelopment()) return Results.StatusCode(503);
        if ((input.LessonId is null) == (input.MeetingId is null) || input.DurationMs <= 0 ||
            input.AvailableFrom is not null && input.AvailableUntil is not null && input.AvailableFrom >= input.AvailableUntil)
            return Results.BadRequest(new { status = "invalid_video" });
        if (input.LessonId is Guid lesson && !await db.Set<CourseLesson>().AnyAsync(item => item.Id == lesson, cancellation) ||
            input.MeetingId is Guid meeting && !await db.Set<LearningMeeting>().AnyAsync(item => item.Id == meeting, cancellation))
            return Results.NotFound();
        var id = Guid.NewGuid();
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "LearningVideos" ("Id", "LessonId", "MeetingId", "DurationMs", "AvailableFrom", "AvailableUntil")
            VALUES ({id}, {input.LessonId}, {input.MeetingId}, {input.DurationMs},
                {input.AvailableFrom?.ToUniversalTime()}, {input.AvailableUntil?.ToUniversalTime()})
            ON CONFLICT DO NOTHING
            """, cancellation);
        return inserted == 1 ? Results.Ok(new { id }) : Results.Conflict(new { status = "video_already_registered" });
    }

    internal static IQueryable<LearningVideo> Available(FoundationDbContext db, string student, int level, DateTimeOffset now) =>
        db.Set<LearningVideo>().Where(video => level > 0 &&
            (video.AvailableFrom == null || video.AvailableFrom <= now) &&
            (video.AvailableUntil == null || video.AvailableUntil > now) &&
            (db.Set<CourseLesson>().Any(lesson => video.LessonId == lesson.Id && !lesson.Archived && lesson.Published &&
                lesson.Module.Published && lesson.Module.Level <= level) ||
             db.Set<LearningMeeting>().Any(meeting => video.MeetingId == meeting.Id && meeting.Published && !meeting.Cancelled &&
                (meeting.ClassId == null || db.Set<ClassEnrollment>().Any(row => row.ClassId == meeting.ClassId && row.StudentId == student)))));

    private static async Task<LearningVideo?> FindAvailable(Guid id, FoundationDbContext db, string student, DateTimeOffset now,
        CancellationToken cancellation)
    {
        var level = await LearningAccess.HighestLevel(db, student, now, cancellation);
        return await Available(db, student, level, now).AsNoTracking().SingleOrDefaultAsync(video => video.Id == id, cancellation);
    }

    private static async Task<IResult> Media(Guid id, ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock,
        IHostEnvironment environment, IConfiguration config, CancellationToken cancellation)
    {
        var video = await FindAvailable(id, db, LearningAccess.UserId(user), clock.GetUtcNow(), cancellation);
        var path = video is null ? null : MediaPath(environment, config, id);
        return MediaResponse(path);
    }

    internal static IResult MediaResponse(string? path) =>
        path is null ? Results.NotFound() : Results.File(path, "video/mp4", enableRangeProcessing: true);

    private static async Task<IResult> Metadata(Guid id, ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock,
        IHostEnvironment environment, IConfiguration config, CancellationToken cancellation)
    {
        var student = LearningAccess.UserId(user);
        var video = await FindAvailable(id, db, student, clock.GetUtcNow(), cancellation);
        if (video is null || MediaPath(environment, config, id) is null) return Results.NotFound();
        var view = await db.Set<VideoView>().AsNoTracking().SingleOrDefaultAsync(item => item.VideoId == id && item.StudentId == student, cancellation);
        return Results.Ok(Progress(video, view));
    }

    private static async Task<IResult> Start(Guid id, ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock,
        IHostEnvironment environment, IConfiguration config, CancellationToken cancellation)
    {
        var student = LearningAccess.UserId(user);
        var now = clock.GetUtcNow();
        if (await FindAvailable(id, db, student, now, cancellation) is null || MediaPath(environment, config, id) is null)
            return Results.NotFound();
        var playback = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "VideoViews" ("VideoId", "StudentId", "PlaybackId", "Sequence", "PositionMs", "ObservedAt", "Playing", "Intervals")
            VALUES ({id}, {student}, {playback}, 0, 0, {now}, FALSE, '[]'::jsonb)
            ON CONFLICT ("VideoId", "StudentId") DO UPDATE
                SET "PlaybackId" = EXCLUDED."PlaybackId", "Sequence" = 0, "Playing" = FALSE
            """, cancellation);
        return Results.Ok(new { playbackId = playback });
    }

    private static async Task<IResult> Observe(Guid id, Observation input, ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock,
        IHostEnvironment environment, IConfiguration config, CancellationToken cancellation)
    {
        var student = LearningAccess.UserId(user);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var view = await db.Set<VideoView>().FromSqlInterpolated($"""
            SELECT * FROM "VideoViews" WHERE "VideoId" = {id} AND "StudentId" = {student} FOR UPDATE
            """).SingleOrDefaultAsync(cancellation);
        if (view is null || view.PlaybackId != input.PlaybackId) return Results.Conflict(new { status = "playback_replaced" });
        var now = clock.GetUtcNow();
        var video = await FindAvailable(id, db, student, now, cancellation);
        if (video is null || MediaPath(environment, config, id) is null) return Results.NotFound();
        if (input.PositionMs < 0 || input.PositionMs > video.DurationMs || input.Sequence <= 0) return Results.BadRequest();
        if (input.Sequence <= view.Sequence) return Results.Ok(Progress(video, view));
        var intervals = ReadIntervals(view);
        if (input.Sequence - view.Sequence == 1 && view.Playing && !input.Discontinuity &&
            CanCount(view.PositionMs, input.PositionMs, now - view.ObservedAt))
        {
            intervals = AddUnique(intervals, new Segment(view.PositionMs, input.PositionMs));
            view.Intervals = JsonSerializer.Serialize(intervals);
        }
        view.Sequence = input.Sequence;
        view.PositionMs = input.PositionMs;
        view.ObservedAt = now;
        view.Playing = input.Playing;
        if (view.CompletedAt is null && ReachesTarget(Watched(intervals), video.DurationMs))
        {
            view.CompletedAt = now;
            await Points.AwardVideo(db, student, video, now, cancellation);
        }
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(Progress(video, view));
    }

    internal static bool CanCount(int start, int end, TimeSpan elapsed) =>
        end > start && elapsed > TimeSpan.Zero && elapsed <= TimeSpan.FromSeconds(20) && end - start <= elapsed.TotalMilliseconds;

    internal static List<Segment> AddUnique(IEnumerable<Segment> intervals, Segment next)
    {
        var merged = new List<Segment>();
        foreach (var item in intervals.Append(next).OrderBy(item => item.Start))
        {
            if (merged.Count > 0 && item.Start <= merged[^1].End)
                merged[^1] = new Segment(merged[^1].Start, Math.Max(item.End, merged[^1].End));
            else
                merged.Add(item);
        }
        return merged;
    }

    internal static bool ReachesTarget(long watched, int duration) => watched * 5 >= (long)duration * 2;
    private static long Watched(IEnumerable<Segment> intervals) => intervals.Sum(item => (long)item.End - item.Start);
    private static List<Segment> ReadIntervals(VideoView view) => JsonSerializer.Deserialize<List<Segment>>(view.Intervals) ?? [];

    private static object Progress(LearningVideo video, VideoView? view) => new
    {
        video.DurationMs,
        watchedMs = view is null ? 0 : Watched(ReadIntervals(view)),
        completed = view?.CompletedAt is not null
    };
}
