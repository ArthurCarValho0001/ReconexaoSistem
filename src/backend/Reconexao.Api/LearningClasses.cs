using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Reconexao.Api;

public sealed class LearningClass
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public int Capacity { get; set; }
}

public sealed class ClassEnrollment
{
    public Guid ClassId { get; set; }
    public required string StudentId { get; set; }
    public required string AllocatedBy { get; set; }
    public DateTimeOffset AllocatedAt { get; set; }
}

internal static class LearningClasses
{
    internal static void Configure(ModelBuilder model)
    {
        model.Entity<LearningClass>(entity =>
        {
            entity.ToTable("LearningClasses", table => table.HasCheckConstraint("CK_LearningClass_Capacity", "\"Capacity\" > 0"));
            entity.Property(item => item.Name).HasMaxLength(180);
        });
        model.Entity<ClassEnrollment>(entity =>
        {
            entity.HasKey(item => new { item.ClassId, item.StudentId });
            entity.HasIndex(item => item.StudentId);
            entity.HasOne<LearningClass>().WithMany().HasForeignKey(item => item.ClassId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(item => item.StudentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<AppUser>().WithMany().HasForeignKey(item => item.AllocatedBy).OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void MapLearningClasses(this WebApplication app)
    {
        var admin = LearningAccess.AdminGroup(app, "/api/admin/classes");
        admin.MapGet("", List);
        admin.MapGet("/{id:guid}/enrollments", Enrollments);
        admin.MapPost("", Save);
        admin.MapPost("/{id:guid}/allocate", Allocate);
        LearningAccess.StudentGroup(app, "/api/student/classes").MapGet("", Mine);
    }

    internal sealed record ClassInput(Guid? Id, string? Name, int Capacity);
    internal sealed record AllocationInput(string? Email);

    private static async Task<IResult> List(FoundationDbContext db, CancellationToken cancellation)
    {
        var enrollments = db.Set<ClassEnrollment>();
        var classes = await db.Set<LearningClass>().AsNoTracking().OrderBy(item => item.Name).ThenBy(item => item.Id)
            .Select(item => new { item.Id, item.Name, item.Capacity, enrolled = enrollments.Count(row => row.ClassId == item.Id) }).ToListAsync(cancellation);
        return Results.Ok(classes);
    }

    private static async Task<IResult> Enrollments(Guid id, int? page, FoundationDbContext db, CancellationToken cancellation)
    {
        const int pageSize = 50;
        var offset = page.GetValueOrDefault();
        if (offset < 0 || offset > (int.MaxValue - pageSize) / pageSize) return Results.BadRequest();
        if (!await db.Set<LearningClass>().AnyAsync(row => row.Id == id, cancellation)) return Results.NotFound();
        var query = from enrollment in db.Set<ClassEnrollment>().AsNoTracking()
                    join student in db.Users.AsNoTracking() on enrollment.StudentId equals student.Id
                    where enrollment.ClassId == id
                    orderby enrollment.AllocatedAt descending, enrollment.StudentId
                    select new { student.Email, enrollment.AllocatedAt };
        var rows = await query.Skip(offset * pageSize).Take(pageSize + 1).ToListAsync(cancellation);
        return Results.Ok(new { items = rows.Take(pageSize), hasNext = rows.Count > pageSize });
    }

    private static async Task<IResult> Save(ClassInput input, FoundationDbContext db, CancellationToken cancellation)
    {
        var name = input.Name?.Trim();
        if (name is null || name.Length is < 1 or > 180 || input.Capacity <= 0)
            return Results.BadRequest(new { status = "invalid_class" });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var item = input.Id is Guid id ? await LockClass(db, id, cancellation)
            : new LearningClass { Id = Guid.NewGuid(), Name = name };
        if (item is null) return Results.NotFound();
        if (input.Id is not null && await db.Set<ClassEnrollment>().CountAsync(row => row.ClassId == item.Id, cancellation) > input.Capacity)
            return Results.Conflict(new { status = "capacity_below_enrollment" });
        item.Name = name;
        item.Capacity = input.Capacity;
        if (input.Id is null) db.Add(item);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { item.Id });
    }

    private static Task<LearningClass?> LockClass(FoundationDbContext db, Guid id, CancellationToken cancellation) =>
        db.Set<LearningClass>().FromSqlInterpolated($"SELECT * FROM \"LearningClasses\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellation);

    private static async Task<IResult> Allocate(Guid id, AllocationInput input, ClaimsPrincipal user, FoundationDbContext db,
        TimeProvider clock, CancellationToken cancellation)
    {
        var student = await LearningAccess.FindStudent(db, input.Email, cancellation);
        if (student is null) return Results.NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        // Every allocation locks the student first and the class second. Capacity changes only lock the class.
        if (await db.Users.FromSqlInterpolated(
            $"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {student} AND \"Role\" = 'aluno' FOR UPDATE")
            .SingleOrDefaultAsync(cancellation) is null)
            return Results.NotFound();
        var item = await LockClass(db, id, cancellation);
        if (item is null) return Results.NotFound();
        var allocations = db.Set<ClassEnrollment>().Where(row => row.StudentId == student);
        if (await allocations.AnyAsync(row => row.ClassId == id, cancellation)) return Results.Ok(new { status = "allocated" });
        if (await allocations.AnyAsync(cancellation)) return Results.Conflict(new { status = "additional_allocation_pending_policy" });
        if (await db.Set<ClassEnrollment>().CountAsync(row => row.ClassId == id, cancellation) >= item.Capacity)
            return Results.Conflict(new { status = "class_full" });
        db.Add(new ClassEnrollment { ClassId = id, StudentId = student, AllocatedBy = LearningAccess.UserId(user), AllocatedAt = clock.GetUtcNow() });
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Results.Ok(new { status = "allocated" });
    }

    private static async Task<IResult> Mine(ClaimsPrincipal user, FoundationDbContext db, TimeProvider clock, CancellationToken cancellation)
    {
        var student = LearningAccess.UserId(user);
        if (!await LearningAccess.ActiveGrants(db, student, clock.GetUtcNow()).AnyAsync(cancellation)) return Results.Forbid();
        var classes = await (from enrollment in db.Set<ClassEnrollment>()
            join item in db.Set<LearningClass>() on enrollment.ClassId equals item.Id
            where enrollment.StudentId == student
            orderby item.Name
            select new { item.Id, item.Name, enrollment.AllocatedAt }).ToListAsync(cancellation);
        return Results.Ok(classes);
    }
}
