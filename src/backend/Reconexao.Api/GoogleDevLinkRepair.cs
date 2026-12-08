using System.Data;
using System.Globalization;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Reconexao.Api;

public sealed record GoogleDevLinkRepairBackup(int Version, string Environment, string Account, string UserId, string Issuer, string Subject, string Email, DateTimeOffset LinkedAt, DateTimeOffset SavedAt);
public sealed record GoogleDevLinkRepairResult(string Status, int RemovedLinks, int InvalidatedAttempts);

public static class GoogleDevLinkRepair
{
    private const string BackupPurpose = "google-dev-link-repair";
    private const string Activity = "t04-forms-prova";

    public static async Task<int> Run(WebApplication app)
    {
        try
        {
            RequireEnvironment(app.Configuration, app.Environment);
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
            var vault = scope.ServiceProvider.GetRequiredService<GoogleVault>();
            var importer = scope.ServiceProvider.GetRequiredService<GoogleFormsImporter>();
            var result = await Execute(db, vault, app.Configuration, app.Environment, importer.Sync, CancellationToken.None);
            Console.WriteLine(JsonSerializer.Serialize(new { status = result.Status, removedLinks = result.RemovedLinks, invalidatedAttempts = result.InvalidatedAttempts }));
            return 0;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            Console.Error.WriteLine("Reparo local recusado; nenhum resultado de sucesso foi confirmado.");
            return 1;
        }
    }

    public static async Task<GoogleDevLinkRepairResult> Execute(FoundationDbContext db, GoogleVault vault, IConfiguration config, IHostEnvironment environment,
        Func<Guid, CancellationToken, Task<GoogleSyncResult>> baseline, CancellationToken cancellation)
    {
        RequireEnvironment(config, environment);
        RequireConnection(db.Database.GetDbConnection().ConnectionString, environment);
        var account = Required(config, "Repair:Account");
        if ((environment.IsDevelopment() && account != "aluno.a@example.test") ||
            (environment.IsEnvironment("Test") && (!account.EndsWith("@example.test", StringComparison.Ordinal) || account.Length > 254))) Deny();
        var expectedIssuer = Required(config, "Repair:ExpectedIssuer");
        var expectedSubject = Required(config, "Repair:ExpectedSubject");
        var expectedEmail = Required(config, "Repair:ExpectedEmail");
        if (expectedIssuer != GoogleIntegration.Issuer) Deny();
        if (!DateTimeOffset.TryParseExact(Required(config, "Repair:ExpectedLinkedAt"), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expectedAt)) Deny();
        var expectedForm = Required(config, "Repair:FormId");
        var backupPath = BackupPath(config, environment);

        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Email == account, cancellation);
        if (user is null || user.Role != "aluno" || user.UserName != account) Deny();
        var link = await db.Set<GoogleIdentityLink>().AsNoTracking().SingleOrDefaultAsync(x => x.UserId == user!.Id, cancellation);
        if (link is null || link.Issuer != expectedIssuer || link.Subject != expectedSubject || link.Email != expectedEmail || link.LinkedAt != expectedAt) Deny();
        var original = Snapshot(environment.EnvironmentName, account, link!);
        var form = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleOrDefaultAsync(x => x.ActivityId == Activity && x.Version == 1, cancellation);
        if (form is null || form.FormId != expectedForm || form.Kind != "proof" || form.Status != "active" || form.Watermark is not null) Deny();
        var formHash = form!.SnapshotHash;
        var owner = await db.Set<GoogleOwnerAuthorization>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, cancellation);
        if (owner?.Status != "authorized") Deny();
        var ownerSubject = owner!.Subject;
        await RequireEmpty(db, cancellation);

        var started = DateTimeOffset.UtcNow;
        var probe = await baseline(form.Id, cancellation);
        if (probe.Status != "synced" || probe.Imported != 0 || probe.Revised != 0 || probe.Unchanged != 0 || probe.Pending != 0) Deny();
        db.ChangeTracker.Clear();
        var checkedForm = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleAsync(x => x.Id == form.Id, cancellation);
        if (checkedForm.LastSyncAt < started || checkedForm.LastSyncAt is null || checkedForm.Status != "active" || checkedForm.Watermark is not null ||
            checkedForm.LastError is not null || checkedForm.SnapshotHash != formHash || checkedForm.Snapshot != form.Snapshot || checkedForm.FormId != expectedForm) Deny();
        await RequireEmpty(db, cancellation);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellation);
        var attempts = await db.Set<GoogleAttempt>().FromSqlInterpolated($"SELECT * FROM \"GoogleAttempt\" WHERE \"UserId\" = {user.Id} AND \"Purpose\" = 'link' ORDER BY \"Id\" FOR UPDATE").ToListAsync(cancellation);
        var lockedUser = await db.Users.FromSqlInterpolated($"SELECT * FROM \"AspNetUsers\" WHERE \"Id\" = {user.Id} FOR UPDATE").SingleOrDefaultAsync(cancellation);
        if (lockedUser is null || lockedUser.Email != account || lockedUser.UserName != account || lockedUser.Role != "aluno") Deny();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72504001)", cancellation);
        var lockedLink = await db.Set<GoogleIdentityLink>().FromSqlInterpolated($"SELECT * FROM \"GoogleIdentityLink\" WHERE \"UserId\" = {user.Id} FOR UPDATE").SingleOrDefaultAsync(cancellation);
        if (lockedLink is null || !SameLink(original, lockedLink)) Deny();
        await db.Database.ExecuteSqlRawAsync("LOCK TABLE \"GoogleImportedResponse\", \"GoogleResponseRevision\" IN SHARE MODE", cancellation);
        await RequireEmpty(db, cancellation);
        var currentOwner = await db.Set<GoogleOwnerAuthorization>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, cancellation);
        var currentForm = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == form.Id, cancellation);
        if (currentOwner?.Status != "authorized" || currentOwner.Subject != ownerSubject || currentForm is null || currentForm.Status != "active" ||
            currentForm.FormId != expectedForm || currentForm.ActivityId != Activity || currentForm.Version != 1 || currentForm.Kind != "proof" ||
            currentForm.SnapshotHash != formHash || currentForm.Snapshot != form.Snapshot || currentForm.Watermark is not null || currentForm.LastSyncAt is null || currentForm.LastSyncAt < started || currentForm.LastError is not null) Deny();

        await WriteAndVerifyBackup(backupPath, original, vault, config, environment, cancellation);
        var removed = await db.Set<GoogleIdentityLink>().Where(x => x.UserId == user.Id && x.Issuer == original.Issuer && x.Subject == original.Subject && x.Email == original.Email && x.LinkedAt == original.LinkedAt).ExecuteDeleteAsync(cancellation);
        if (removed != 1) Deny();
        var invalidated = 0;
        foreach (var attempt in attempts)
        {
            if (attempt.Status is "awaiting_google" or "candidate")
            {
                attempt.Status = "invalidated_dev_repair"; attempt.ProtectedData = ""; invalidated++;
            }
        }
        lockedUser!.CurrentSessionId = null;
        GoogleIntegration.Audit(db, "google_link_cleared_dev_proof", user.Id);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return new("repaired", removed, invalidated);
    }

    private static void RequireEnvironment(IConfiguration config, IHostEnvironment environment)
    {
        if (!OperatingSystem.IsWindows() || (!environment.IsDevelopment() && !environment.IsEnvironment("Test")) || !GoogleIntegration.Enabled(config)) Deny();
        var raw = Required(config, "ConnectionStrings:Database");
        RequireConnection(raw, environment);
    }
    private static void RequireConnection(string raw, IHostEnvironment environment)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Host", "Port", "Database", "Username", "Password", "Timeout", "Command Timeout", "Include Error Detail" };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = field.IndexOf('=');
            if (separator < 1) Deny();
            var name = field[..separator].Trim();
            if (!allowed.Contains(name) || !seen.Add(name)) Deny();
        }
        var connection = new NpgsqlConnectionStringBuilder(raw);
        var dev = environment.IsDevelopment();
        if (connection.Host != "127.0.0.1" || connection.Port != (dev ? 55432 : 55433) ||
            connection.Database != (dev ? "reconexao_dev" : "reconexao_test") || connection.Username != (dev ? "reconexao_dev_app" : "reconexao_test_app")) Deny();
    }
    private static string BackupPath(IConfiguration config, IHostEnvironment environment)
    {
        var path = Required(config, "Repair:BackupPath");
        if (!Path.IsPathFullyQualified(path)) Deny();
        var full = Path.GetFullPath(path);
        var keys = Required(config, "Google:KeysPath");
        if (!Path.IsPathFullyQualified(keys)) Deny();
        var privateRoot = Directory.GetParent(Path.GetFullPath(keys))?.FullName;
        if (privateRoot is null) Deny();
        var root = Path.GetFullPath(Path.Combine(privateRoot, "repairs")) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || Path.GetExtension(full) != ".protected") Deny();
        for (var parent = new DirectoryInfo(Path.GetDirectoryName(full)!); parent is not null; parent = parent.Parent)
        {
            if (!parent.Exists || (parent.Attributes & FileAttributes.ReparsePoint) != 0) Deny();
        }
        return full;
    }
    private static async Task RequireEmpty(FoundationDbContext db, CancellationToken cancellation)
    {
        if (await db.Set<GoogleImportedResponse>().AnyAsync(cancellation) || await db.Set<GoogleResponseRevision>().AnyAsync(cancellation)) Deny();
    }
    private static GoogleDevLinkRepairBackup Snapshot(string environment, string account, GoogleIdentityLink link) =>
        new(1, environment, account, link.UserId, link.Issuer, link.Subject, link.Email, link.LinkedAt, DateTimeOffset.UtcNow);
    private static bool SameLink(GoogleDevLinkRepairBackup saved, GoogleIdentityLink link) =>
        saved.UserId == link.UserId && saved.Issuer == link.Issuer && saved.Subject == link.Subject && saved.Email == link.Email && saved.LinkedAt == link.LinkedAt;

    private static async Task WriteAndVerifyBackup(string path, GoogleDevLinkRepairBackup snapshot, GoogleVault vault, IConfiguration config, IHostEnvironment environment, CancellationToken cancellation)
    {
        if (!OperatingSystem.IsWindows()) throw new InvalidOperationException("Reparo local recusado.");
        var directory = new DirectoryInfo(Path.GetDirectoryName(path)!);
        if (!directory.Exists) throw new InvalidOperationException("Reparo local recusado.");
        using var identity = WindowsIdentity.GetCurrent();
        var owner = identity.User ?? throw new InvalidOperationException("Reparo local recusado.");
        var encrypted = vault.Protect(JsonSerializer.Serialize(snapshot), BackupPurpose);
        await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            var acl = new FileSecurity();
            acl.SetOwner(owner); acl.SetAccessRuleProtection(true, false);
            acl.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl, AccessControlType.Allow));
            new FileInfo(path).SetAccessControl(acl);
            await output.WriteAsync(Encoding.UTF8.GetBytes(encrypted), cancellation);
            await output.FlushAsync(cancellation); output.Flush(true);
        }
        var read = await File.ReadAllTextAsync(path, cancellation);
        var verified = JsonSerializer.Deserialize<GoogleDevLinkRepairBackup>(vault.Unprotect(read, BackupPurpose));
        if (verified != snapshot) Deny();
        using var reopenedVault = new GoogleVault(config, environment);
        var recovered = JsonSerializer.Deserialize<GoogleDevLinkRepairBackup>(reopenedVault.Unprotect(await File.ReadAllTextAsync(path, cancellation), BackupPurpose));
        if (recovered != snapshot) Deny();
    }
    private static string Required(IConfiguration config, string key) => !string.IsNullOrWhiteSpace(config[key]) ? config[key]! : throw new InvalidOperationException("Reparo local recusado.");
    [System.Diagnostics.CodeAnalysis.DoesNotReturn]
    private static void Deny() => throw new InvalidOperationException("Reparo local recusado.");
}
