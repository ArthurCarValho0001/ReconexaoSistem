using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class GoogleDevLinkRepairTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "reconexao-google-repair-" + Guid.NewGuid().ToString("N"));
    private readonly string account = "repair-" + Guid.NewGuid().ToString("N") + "@example.test";
    private readonly List<string> userIds = [];
    private FoundationDbContext db = null!;
    private IConfigurationRoot config = null!;
    private GoogleVault vault = null!;
    private HostEnvironment environment = null!;
    private GoogleIdentityLink link = null!;
    private GoogleFormRegistration form = null!;
    private GoogleOwnerAuthorization owner = null!;
    private AppUser user = null!;
    private AppUser other = null!;
    private int baselineCalls;

    public async Task InitializeAsync()
    {
        if (!OperatingSystem.IsWindows()) throw new InvalidOperationException("Prova DPAPI exige Windows.");
        var connection = Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION") ?? throw new InvalidOperationException("Use comando local test.");
        var target = new NpgsqlConnectionStringBuilder(connection);
        if (target.Host != "127.0.0.1" || target.Port != 55433 || target.Database != "reconexao_test" || target.Username != "reconexao_test_app") throw new InvalidOperationException("Somente test isolado.");
        db = new FoundationDbContext(new DbContextOptionsBuilder<FoundationDbContext>().UseNpgsql(connection).Options);
        await db.Database.MigrateAsync();
        if (await db.Set<GoogleOwnerAuthorization>().AnyAsync() || await db.Set<GoogleFormRegistration>().AnyAsync(x => x.ActivityId == "t04-forms-prova" && x.Version == 1)) throw new InvalidOperationException("Fixtures de manutenção exigem recursos exclusivos de teste.");
        Directory.CreateDirectory(Path.Combine(directory, "repairs"));
        environment = new HostEnvironment { EnvironmentName = "Test", ContentRootPath = directory };
        config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Database"] = connection, ["Google:Enabled"] = "true", ["Google:KeysPath"] = Path.Combine(directory, "keys-test"),
            ["Repair:Account"] = account, ["Repair:ExpectedIssuer"] = GoogleIntegration.Issuer,
            ["Repair:BackupPath"] = Path.Combine(directory, "repairs", "fixture.protected")
        }).Build();
        vault = new GoogleVault(config, environment);
        user = User(account, "aluno"); other = User("other-" + Guid.NewGuid().ToString("N") + "@example.test", "aluno");
        var admin = User("repair-admin-" + Guid.NewGuid().ToString("N") + "@example.test", "admin");
        db.Users.AddRange(user, other, admin); userIds.AddRange(new[] { user.Id, other.Id, admin.Id });
        link = new() { UserId = user.Id, Issuer = GoogleIntegration.Issuer, Subject = "FICTICIO_SUB_A_" + Guid.NewGuid().ToString("N"), Email = "ficticio-a-" + Guid.NewGuid().ToString("N") + "@gmail.com", LinkedAt = DateTimeOffset.UtcNow.AddHours(-1) };
        db.Add(link);
        db.Add(new GoogleIdentityLink { UserId = other.Id, Issuer = GoogleIntegration.Issuer, Subject = "FICTICIO_SUB_B_" + Guid.NewGuid().ToString("N"), Email = "ficticio-b-" + Guid.NewGuid().ToString("N") + "@gmail.com", LinkedAt = DateTimeOffset.UtcNow.AddHours(-1) });
        owner = new() { Id = 1, Subject = "FICTICIO_OWNER", Status = "authorized", AuthorizedBy = admin.Id, AuthorizedAt = DateTimeOffset.UtcNow.AddDays(-1), ProtectedTokens = vault.Protect("FICTICIO_TOKENS", "owner-tokens") };
        db.Add(owner);
        form = new() { Id = Guid.NewGuid(), ActivityId = "t04-forms-prova", Version = 1, Kind = "proof", FormId = "FICTICIO_FORM", Snapshot = "FICTICIO_SNAPSHOT", SnapshotHash = "FICTICIO_HASH", Status = "active", RegisteredBy = admin.Id, RegisteredAt = DateTimeOffset.UtcNow.AddDays(-1), NextSyncAt = DateTimeOffset.UtcNow.AddDays(1), LastCompleteScanAt = DateTimeOffset.UtcNow.AddHours(-1) };
        db.Add(form);
        foreach (var tuple in new[] { (user.Id, "link", "candidate"), (user.Id, "link", "awaiting_google"), (user.Id, "link", "used"), (user.Id, "link", "failed"), (user.Id, "link", "expired"), (user.Id, "owner", "candidate"), (other.Id, "link", "candidate") })
            db.Add(new GoogleAttempt { Id = Guid.NewGuid(), UserId = tuple.Item1, Purpose = tuple.Item2, Status = tuple.Item3, StateHash = Guid.NewGuid().ToString("N"), CorrelationHash = "FICTICIO", SessionHash = "FICTICIO", ProtectedData = tuple.Item3 is "used" or "failed" or "expired" ? "" : "FICTICIO_TEMPORARY", ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(5) });
        db.Reports.Add(new PrivateReport { AuthorId = user.Id, Text = "Relato fictício preservado na manutenção", CreatedAt = DateTimeOffset.UtcNow });
        GoogleIntegration.Audit(db, "FICTICIO_EXISTING_AUDIT", user.Id);
        await db.SaveChangesAsync(); await db.Entry(link).ReloadAsync();
        config["Repair:ExpectedSubject"] = link.Subject; config["Repair:ExpectedEmail"] = link.Email;
        config["Repair:ExpectedLinkedAt"] = link.LinkedAt.ToString("O", CultureInfo.InvariantCulture); config["Repair:FormId"] = form.FormId;
        db.ChangeTracker.Clear();
    }

    public async Task DisposeAsync()
    {
        db.ChangeTracker.Clear();
        var responses = db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == form.Id).Select(x => x.Id);
        await db.Set<GoogleResponseRevision>().Where(x => responses.Contains(x.ResponseId)).ExecuteDeleteAsync();
        await db.Set<GoogleImportedResponse>().Where(x => x.RegistrationId == form.Id).ExecuteDeleteAsync();
        await db.Set<GoogleFormRegistration>().Where(x => x.Id == form.Id).ExecuteDeleteAsync();
        await db.Set<GoogleOwnerAuthorization>().Where(x => userIds.Contains(x.AuthorizedBy)).ExecuteDeleteAsync();
        await db.Set<GoogleAttempt>().Where(x => userIds.Contains(x.UserId)).ExecuteDeleteAsync();
        await db.Set<GoogleIdentityLink>().Where(x => userIds.Contains(x.UserId)).ExecuteDeleteAsync();
        await db.Set<GoogleAuditEvent>().Where(x => x.ActorId != null && userIds.Contains(x.ActorId)).ExecuteDeleteAsync();
        await db.Reports.Where(x => userIds.Contains(x.AuthorId)).ExecuteDeleteAsync();
        await db.Users.Where(x => userIds.Contains(x.Id)).ExecuteDeleteAsync();
        await db.DisposeAsync(); vault.Dispose();
        var full = Path.GetFullPath(directory);
        var temporaryRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(temporaryRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Temporário inválido.");
        if (Directory.Exists(full)) Directory.Delete(full, true);
    }

    private static AppUser User(string email, string role)
    {
        var user = new AppUser { Id = Guid.NewGuid().ToString("N"), UserName = email, Email = email, NormalizedUserName = email.ToUpperInvariant(), NormalizedEmail = email.ToUpperInvariant(), Role = role, SecurityStamp = Guid.NewGuid().ToString("N"), CurrentSessionId = Guid.NewGuid().ToString("N") };
        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, "Ficticia-Aa1!" + Guid.NewGuid().ToString("N"));
        return user;
    }
    private Task<GoogleDevLinkRepairResult> Execute(Func<Guid, CancellationToken, Task<GoogleSyncResult>>? probe = null) => GoogleDevLinkRepair.Execute(db, vault, config, environment, probe ?? Baseline, CancellationToken.None);
    private async Task<GoogleSyncResult> Baseline(Guid id, CancellationToken cancellation)
    {
        baselineCalls++;
        var row = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id, cancellation);
        Assert.Null(row.Watermark);
        row.LastSyncAt = DateTimeOffset.UtcNow; row.LastCompleteScanAt = DateTimeOffset.UtcNow; row.LastError = null;
        await db.SaveChangesAsync(cancellation);
        return new("synced", 0, 0, 0, 0);
    }
    private async Task<string> PreservedState()
    {
        db.ChangeTracker.Clear();
        var users = await db.Users.AsNoTracking().Where(x => userIds.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync();
        var attempts = await db.Set<GoogleAttempt>().AsNoTracking().Where(x => userIds.Contains(x.UserId)).OrderBy(x => x.Id).ToListAsync();
        var links = await db.Set<GoogleIdentityLink>().AsNoTracking().Where(x => userIds.Contains(x.UserId)).OrderBy(x => x.UserId).ToListAsync();
        var audits = await db.Set<GoogleAuditEvent>().AsNoTracking().Where(x => x.ActorId != null && userIds.Contains(x.ActorId)).OrderBy(x => x.Id).ToListAsync();
        return JsonSerializer.Serialize(new { users, attempts, links, audits });
    }

    [Fact]
    public async Task SuccessCreatesVerifiedDpapiBackupClearsOnlyAAndPreservesOtherData()
    {
        var priorUser = await db.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
        var priorOther = JsonSerializer.Serialize(await db.Users.AsNoTracking().SingleAsync(x => x.Id == other.Id));
        var priorOtherLink = JsonSerializer.Serialize(await db.Set<GoogleIdentityLink>().AsNoTracking().SingleAsync(x => x.UserId == other.Id));
        var priorOwner = JsonSerializer.Serialize(await db.Set<GoogleOwnerAuthorization>().AsNoTracking().SingleAsync());
        var priorReport = JsonSerializer.Serialize(await db.Reports.AsNoTracking().SingleAsync(x => x.AuthorId == user.Id));
        var priorForm = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleAsync(x => x.Id == form.Id);
        var result = await Execute(); Assert.Equal("repaired", result.Status); Assert.Equal(1, result.RemovedLinks); Assert.Equal(2, result.InvalidatedAttempts); Assert.Equal(1, baselineCalls);
        db.ChangeTracker.Clear();
        Assert.False(await db.Set<GoogleIdentityLink>().AnyAsync(x => x.UserId == user.Id));
        var after = await db.Users.AsNoTracking().SingleAsync(x => x.Id == user.Id);
        Assert.Null(after.CurrentSessionId); Assert.Equal(priorUser.PasswordHash, after.PasswordHash); Assert.Equal(priorUser.SecurityStamp, after.SecurityStamp);
        Assert.Equal(priorOther, JsonSerializer.Serialize(await db.Users.AsNoTracking().SingleAsync(x => x.Id == other.Id)));
        Assert.Equal(priorOtherLink, JsonSerializer.Serialize(await db.Set<GoogleIdentityLink>().AsNoTracking().SingleAsync(x => x.UserId == other.Id)));
        Assert.Equal(priorOwner, JsonSerializer.Serialize(await db.Set<GoogleOwnerAuthorization>().AsNoTracking().SingleAsync()));
        Assert.Equal(priorReport, JsonSerializer.Serialize(await db.Reports.AsNoTracking().SingleAsync(x => x.AuthorId == user.Id)));
        var afterForm = await db.Set<GoogleFormRegistration>().AsNoTracking().SingleAsync(x => x.Id == form.Id);
        Assert.Equal(priorForm.Snapshot, afterForm.Snapshot); Assert.Equal(priorForm.Version, afterForm.Version); Assert.Equal(priorForm.Status, afterForm.Status);
        var aAttempts = await db.Set<GoogleAttempt>().AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync();
        Assert.All(aAttempts.Where(x => x.Purpose == "link"), x => Assert.Empty(x.ProtectedData));
        Assert.Single(aAttempts, x => x.Purpose == "link" && x.Status == "used"); Assert.Single(aAttempts, x => x.Purpose == "owner" && x.Status == "candidate" && x.ProtectedData == "FICTICIO_TEMPORARY");
        Assert.Single(aAttempts, x => x.Purpose == "link" && x.Status == "failed"); Assert.Single(aAttempts, x => x.Purpose == "link" && x.Status == "expired");
        Assert.Equal(1, await db.Set<GoogleAuditEvent>().CountAsync(x => x.ActorId == user.Id && x.Event == "google_link_cleared_dev_proof"));
        var ciphertext = await File.ReadAllTextAsync(config["Repair:BackupPath"]!);
        Assert.DoesNotContain(link.Subject, ciphertext); Assert.DoesNotContain(link.Email, ciphertext);
        using var reopenedVault = new GoogleVault(config, environment);
        var backup = JsonSerializer.Deserialize<GoogleDevLinkRepairBackup>(reopenedVault.Unprotect(ciphertext, "google-dev-link-repair"))!;
        Assert.Equal(link.Subject, backup.Subject); Assert.Equal(link.Email, backup.Email); Assert.Equal(link.LinkedAt, backup.LinkedAt); Assert.Equal(user.Id, backup.UserId);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task RejectsProductionAndWrongEnvironmentTargetBeforeBaseline(string name)
    {
        var before = await PreservedState(); environment.EnvironmentName = name;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Execute());
        Assert.Equal(0, baselineCalls); Assert.Equal(before, await PreservedState());
    }

    [Theory]
    [InlineData("Repair:ExpectedSubject", "FICTICIO_OTHER_SUBJECT")]
    [InlineData("Repair:ExpectedEmail", "ficticio-other@gmail.com")]
    [InlineData("Repair:ExpectedIssuer", "https://invalid.example.test")]
    [InlineData("Repair:ExpectedLinkedAt", "2020-01-01T00:00:00.0000000+00:00")]
    [InlineData("Repair:FormId", "FICTICIO_OTHER_FORM")]
    public async Task MismatchedExpectedIdentityOrFormPreservesState(string key, string value)
    {
        var before = await PreservedState(); config[key] = value;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Execute()); Assert.Equal(0, baselineCalls); Assert.Equal(before, await PreservedState());
    }

    [Theory]
    [InlineData("Repair:Account", "aluno.b@example.test")]
    [InlineData("ConnectionStrings:Database", "Host=127.0.0.1;Port=55432;Database=reconexao_dev;Username=reconexao_dev_app")]
    [InlineData("ConnectionStrings:Database", "Host=127.0.0.1;Host=127.0.0.1;Port=55433;Database=reconexao_test;Username=reconexao_test_app")]
    [InlineData("ConnectionStrings:Database", "Host=remote.example.test;Port=55433;Database=reconexao_test;Username=reconexao_test_app")]
    [InlineData("Repair:BackupPath", "C:/invalid-repair-target.protected")]
    public async Task OtherTargetAccountOrBackupPathIsRejectedBeforeBaseline(string key, string value)
    {
        var before = await PreservedState(); config[key] = value;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Execute()); Assert.Equal(0, baselineCalls); Assert.Equal(before, await PreservedState());
    }

    [Theory]
    [InlineData("status")]
    [InlineData("count")]
    [InlineData("freshness")]
    [InlineData("schema")]
    public async Task BaselineFailureCountStalenessOrChangePreservesLinkSessionAttemptsAudit(string failure)
    {
        var before = await PreservedState();
        await Assert.ThrowsAsync<InvalidOperationException>(() => Execute(async (id, ct) =>
        {
            if (failure != "freshness") await Baseline(id, ct);
            if (failure == "schema") { var row = await db.Set<GoogleFormRegistration>().SingleAsync(x => x.Id == id, ct); row.SnapshotHash = "FICTICIO_CHANGED"; await db.SaveChangesAsync(ct); }
            return new(failure == "status" ? "provider_unavailable" : "synced", failure == "count" ? 1 : 0, 0, 0, 0);
        }));
        Assert.Equal(before, await PreservedState()); Assert.False(File.Exists(config["Repair:BackupPath"]));
    }

    [Fact]
    public async Task ExistingBackupFailsWithoutOverwritingOrChangingDatabase()
    {
        await File.WriteAllTextAsync(config["Repair:BackupPath"]!, "FICTICIO_EXISTING_BACKUP"); var before = await PreservedState();
        await Assert.ThrowsAsync<IOException>(() => Execute());
        Assert.Equal("FICTICIO_EXISTING_BACKUP", await File.ReadAllTextAsync(config["Repair:BackupPath"]!)); Assert.Equal(before, await PreservedState());
    }

    [Fact]
    public async Task BackupNotRecoverableFromPersistedKeyringBlocksDeletion()
    {
        var before = await PreservedState();
        using var transientVault = new GoogleVault(new EphemeralDataProtectionProvider());
        await Assert.ThrowsAsync<CryptographicException>(() => GoogleDevLinkRepair.Execute(db, transientVault, config, environment, Baseline, CancellationToken.None));
        Assert.Equal(1, baselineCalls); Assert.Equal(before, await PreservedState());
        Assert.True(File.Exists(config["Repair:BackupPath"]));
        Assert.True(await db.Set<GoogleIdentityLink>().AnyAsync(x => x.UserId == user.Id));
        Assert.False(await db.Set<GoogleAuditEvent>().AnyAsync(x => x.ActorId == user.Id && x.Event == "google_link_cleared_dev_proof"));
    }

    [Fact]
    public async Task ResponseAndRevisionAnywhereBlockRepairBeforeBaseline()
    {
        var response = new GoogleImportedResponse { RegistrationId = form.Id, ResponseId = "FICTICIO_RESPONSE", ContentHash = "FICTICIO_HASH", ProtectedResponse = "FICTICIO_RESPONSE", State = "unlinked", CreatedAt = DateTimeOffset.UtcNow, SubmittedAt = DateTimeOffset.UtcNow, ReceivedAt = DateTimeOffset.UtcNow, ProcessedAt = DateTimeOffset.UtcNow };
        db.Add(response); await db.SaveChangesAsync();
        db.Add(new GoogleResponseRevision { ResponseId = response.Id, ContentHash = "FICTICIO_HASH", ProtectedResponse = "FICTICIO_REVISION", SubmittedAt = DateTimeOffset.UtcNow, ObservedAt = DateTimeOffset.UtcNow }); await db.SaveChangesAsync();
        var before = await PreservedState(); await Assert.ThrowsAsync<InvalidOperationException>(() => Execute());
        Assert.Equal(0, baselineCalls); Assert.Equal(before, await PreservedState());
        Assert.Equal(1, await db.Set<GoogleImportedResponse>().CountAsync(x => x.RegistrationId == form.Id)); Assert.Equal(1, await db.Set<GoogleResponseRevision>().CountAsync(x => x.ResponseId == response.Id));
    }

    [Fact]
    public async Task FailureAfterDeleteRollsBackLinkSessionAttemptsAndAudit()
    {
        var before = await PreservedState();
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"GoogleAuditEvent\" ADD CONSTRAINT \"CK_RepairFixture_Reject\" CHECK (\"Event\" <> 'google_link_cleared_dev_proof')");
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() => Execute());
            Assert.Equal(before, await PreservedState());
            Assert.True(File.Exists(config["Repair:BackupPath"]));
        }
        finally { await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"GoogleAuditEvent\" DROP CONSTRAINT \"CK_RepairFixture_Reject\""); }
    }

    private sealed class HostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Reconexao.Api";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
