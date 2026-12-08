using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class NotificationTests
{
    private sealed class EnvironmentStub : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Reconexao.IntegrationTests";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class Clock(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Receiver : INotificationDelivery
    {
        public bool Available { get; set; } = true;
        internal HashSet<Guid> Receipts { get; } = [];
        internal bool LoseFirstAcknowledgement { get; set; } = true;
        public Task<NotificationReceipt> Deliver(Guid key, NotificationMessage message, CancellationToken cancellation)
        {
            Receipts.Add(key);
            if (LoseFirstAcknowledgement)
            {
                LoseFirstAcknowledgement = false;
                throw new TimeoutException();
            }
            return Task.FromResult(NotificationReceipt.ProviderAccepted);
        }
    }

    [Fact]
    public async Task LocalCaptureIsAtomicOnReplayAndDisabledInProduction()
    {
        var directory = Directory.CreateTempSubdirectory("reconexao-mail-test-");
        var key = Guid.NewGuid();
        var file = Path.Combine(directory.FullName, "notifications", $"{key:N}.json");
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:EmailAdapter"] = "Local", ["Auth:LocalEmailPath"] = directory.FullName
            }).Build();
            var environment = new EnvironmentStub();
            var delivery = new NotificationLocalDelivery(environment, config);
            var message = new NotificationMessage("aluno@example.test", "Aviso fictício", "Mensagem fictícia");
            var receipts = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => delivery.Deliver(key, message, default)));
            Assert.All(receipts, receipt => Assert.Equal(NotificationReceipt.CapturedLocally, receipt));
            Assert.Equal(file, Assert.Single(Directory.GetFiles(Path.GetDirectoryName(file)!)));
            Assert.Contains("LOCAL_SIMULADO", await File.ReadAllTextAsync(file));
            environment.EnvironmentName = "Production";
            Assert.False(delivery.Available);
            await Assert.ThrowsAsync<InvalidOperationException>(() => delivery.Deliver(key, message, default));
        }
        finally
        {
            File.Delete(file);
            if (Directory.Exists(Path.GetDirectoryName(file))) Directory.Delete(Path.GetDirectoryName(file)!);
            directory.Delete();
        }
    }

    [Fact]
    public async Task DueNoticesSurviveMissingTransportRetryWithSameKeyAndIgnoreShorterGrant()
    {
        var connection = new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("RECONEXAO_TEST_CONNECTION"));
        if (connection.Host != "127.0.0.1" || connection.Port != 55433 || connection.Database != "reconexao_test" ||
            connection.Username != "reconexao_test_app") throw new InvalidOperationException("Requer PostgreSQL Test isolado.");
        var options = new DbContextOptionsBuilder<FoundationDbContext>().UseNpgsql(connection.ConnectionString).Options;
        var start = new DateTimeOffset(1973, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var clock = new Clock(start);
        var student = new AppUser { Role = "aluno", UserName = "fixture-" + Guid.NewGuid().ToString("N"), Email = "aluno@example.test" };
        var owner = new AppUser { Role = "admin", UserName = "fixture-" + Guid.NewGuid().ToString("N") };
        var delivery = new Receiver { Available = false };
        var config = new ConfigurationBuilder().Build();
        var env = new EnvironmentStub();
        var protection = new EphemeralDataProtectionProvider();
        await using var db = new FoundationDbContext(options);
        await db.Database.MigrateAsync();
        db.AddRange(student, owner);
        await db.SaveChangesAsync();
        async Task Run()
        {
            await using var next = new FoundationDbContext(options);
            await new NotificationService(next, clock, protection, delivery, config, env).Run(default);
        }
        try
        {
            foreach (var days in new[] { 59, 62 })
                db.Add(new LearningGrant { Id = Guid.NewGuid(), StudentId = student.Id, GrantedBy = owner.Id,
                    Reason = "Fixture comunicação", StartsAt = start, EndsAt = start.AddDays(days) });
            await db.SaveChangesAsync();
            var notices = db.Set<NotificationEmail>().AsNoTracking().Where(row => row.StudentId == student.Id);
            await Run();
            Assert.Empty(await notices.ToListAsync());
            clock.Now = start.AddDays(2);
            await Run();
            Assert.Equal("pending", (await notices.SingleAsync()).Status);
            delivery.Available = true;
            await Run();
            var first = await notices.SingleAsync();
            Assert.Equal("retry", first.Status);
            Assert.Contains(first.Id, delivery.Receipts);
            clock.Now = first.NextAttemptAt;
            await Run();
            await Run();
            Assert.Equal("delivered", (await notices.SingleAsync()).Status);
            Assert.Single(delivery.Receipts);
            clock.Now = start.AddDays(62);
            await Run();
            Assert.Equal(2, await notices.CountAsync(row => row.Status == "delivered"));
            Assert.Equal(2, delivery.Receipts.Count);
        }
        finally
        {
            await db.Set<NotificationEmail>().Where(row => row.StudentId == student.Id).ExecuteDeleteAsync();
            await db.Set<LearningGrant>().Where(row => row.StudentId == student.Id).ExecuteDeleteAsync();
            await db.Users.Where(user => user.Id == student.Id || user.Id == owner.Id).ExecuteDeleteAsync();
        }
    }
}
