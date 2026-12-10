using Microsoft.EntityFrameworkCore;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed class LearningLogicTests
{
    [Fact]
    public void LedgerRequiresAnExistingOwnerAndTheMigrationMatchesTheModel()
    {
        using var db = new FoundationDbContext(new DbContextOptionsBuilder<FoundationDbContext>()
            .UseNpgsql("Database=reconexao_test", options => options.SetPostgresVersion(18, 0)).Options);
        var award = db.Model.FindEntityType(typeof(PointAward))!;
        var owner = Assert.Single(award.GetForeignKeys(), key => key.PrincipalEntityType.ClrType == typeof(AppUser));
        Assert.Equal(nameof(PointAward.UserId), Assert.Single(owner.Properties).Name);
        Assert.Equal(DeleteBehavior.Restrict, owner.DeleteBehavior);
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task PrivateVideoStorageRejectsInvalidAndOversizedFilesAndPreservesFirstUpload()
    {
        var directory = Directory.CreateTempSubdirectory();
        var id = Guid.NewGuid();
        byte[] media = Convert.FromHexString("000000106674797069736F6D00000000");
        async Task<int?> Upload(byte[] data, int limit, long? declared = null)
        {
            using var input = new MemoryStream(data);
            var result = await LearningVideos.StoreVideo(directory.FullName, id, input, limit, default, declared);
            return ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)result).StatusCode;
        }
        try
        {
            Assert.Equal(400, await Upload(new byte[16], 16));
            Assert.Equal(413, await Upload(media, 15));
            Assert.Equal(400, await Upload(media, 32, 20));
            using var interrupted = new MemoryStream(media);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                LearningVideos.StoreVideo(directory.FullName, id, interrupted, 32, new CancellationToken(true)));
            Assert.Empty(directory.GetFiles());
            var statuses = await Task.WhenAll(Upload(media, 16), Upload(media, 16));
            Assert.Equal(new int?[] { 204, 409 }, statuses.Order().ToArray());
            Assert.Equal(media, await File.ReadAllBytesAsync(Assert.Single(directory.GetFiles()).FullName));
        }
        finally { directory.Delete(true); }
    }

    [Theory]
    [InlineData("pending", "confirmed", "confirmed")]
    [InlineData("confirmed", "chargeback", "chargeback")]
    [InlineData("pending", "refunded", "refunded")]
    [InlineData("refunded", "confirmed", "refunded")]
    public void LateConfirmationCannotUndoReversal(string current, string received, string expected) =>
        Assert.Equal(expected, PurchasePayments.NextStatus(current, received));

    [Theory]
    [InlineData(1, true, 0, true)]
    [InlineData(2, true, 199, false)]
    [InlineData(2, true, 200, true)]
    [InlineData(2, false, 200, false)]
    [InlineData(3, true, 200, false)]
    public void ProgressionRequiresActiveAccessAndTheApprovedBalance(int level, bool active, long balance, bool expected) =>
        Assert.Equal(expected, LearningAccess.LevelAllowed(level, active, balance));

    [Fact]
    public void FirstPeriodPreservesLocalCalendarAndDefersLeapBoundary()
    {
        var normal = new DateTimeOffset(2026, 12, 4, 16, 0, 0, TimeSpan.Zero);
        Assert.Equal(normal.AddYears(2), LearningAccess.FirstPeriodEnd(normal));
        var leapDay = new DateTimeOffset(2028, 2, 29, 16, 0, 0, TimeSpan.Zero);
        Assert.Null(LearningAccess.FirstPeriodEnd(leapDay));
    }

    [Fact]
    public void VideoUnionsIntervalsAndCreditsOnlyAtFortyPercent()
    {
        var intervals = LearningVideos.AddUnique([new(0, 100), new(200, 400)], new(50, 300));
        Assert.Equal(new LearningVideos.Segment(0, 400), Assert.Single(intervals));
        Assert.Single(LearningVideos.AddUnique(intervals, new(100, 200)));
        Assert.False(LearningVideos.ReachesTarget(399, 1000));
        Assert.True(LearningVideos.ReachesTarget(400, 1000));
    }

    [Theory]
    [InlineData(0, 4999, 5, true)]
    [InlineData(0, 6000, 5, false)]
    [InlineData(5000, 0, 5, false)]
    [InlineData(0, 5000, 21, false)]
    public void VideoRejectsImpossibleMovementsAndLongObservationGaps(int start, int end, int seconds, bool expected) =>
        Assert.Equal(expected, LearningVideos.CanCount(start, end, TimeSpan.FromSeconds(seconds)));

    [Theory]
    [InlineData("https://meet.google.com/ficticio", true)]
    [InlineData("https://us02web.zoom.us/j/1", true)]
    [InlineData("https://zoom.us.example.test/j/1", false)]
    [InlineData("http://meet.google.com/ficticio", false)]
    public void MeetingUrlUsesSupportedExternalProviders(string url, bool allowed) =>
        Assert.Equal(allowed, LearningMeetings.IsMeetingUrl(url));
}
