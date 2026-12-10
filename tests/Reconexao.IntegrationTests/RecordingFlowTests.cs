using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests
{
    [Fact]
    public async Task PrivateRecordingCreditsUniqueIntervalsAndHonorsUpdatedWindow()
    {
        using var formsOwner = Client();
        await Login(formsOwner, admin);
        await Initial(formsOwner, clock.Now.AddMinutes(-1));
        await using var mediaFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Learning:PrivateVideosPath", Path.Combine(directory, "videos"));
        });
        using var owner = Client(mediaFactory);
        using var learner = Client(mediaFactory);
        await Login(owner, admin);
        await Login(learner, student);
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/learning/access/manual",
            new { requestId = Guid.NewGuid(), email = student.Email, reason = "Fixture gravação" })).StatusCode);
        var meeting = await Post(owner, "/api/admin/events/meetings", new {
            title = "Fixture gravação", joinUrl = "https://meet.google.com/ficticio", startsAt = clock.Now,
            opensAt = clock.Now.AddMinutes(-1), closesAt = clock.Now.AddMinutes(1), published = true
        });
        meeting.EnsureSuccessStatusCode();
        var meetingId = (await meeting.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        createdMeetings.Add(meetingId);
        var created = await Post(owner, "/api/admin/videos", new { meetingId, durationMs = 10000 });
        created.EnsureSuccessStatusCode();
        var videoId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var path = $"/api/student/videos/{videoId}";
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FoundationDbContext>();
        try
        {
            var bytes = Convert.FromHexString("000000106674797069736F6D00000000");
            using var upload = new HttpRequestMessage(HttpMethod.Post, $"/api/admin/videos/{videoId}/file") { Content = new ByteArrayContent(bytes) };
            upload.Content.Headers.ContentType = new("video/mp4");
            var csrf = await owner.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
            upload.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString());
            Assert.Equal(HttpStatusCode.NoContent, (await owner.SendAsync(upload)).StatusCode);
            Assert.Equal(bytes, await learner.GetByteArrayAsync(path + "/media"));
            var start = await Post(learner, path + "/playback", new { });
            var playbackId = (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("playbackId").GetGuid();
            async Task<JsonElement> Observe(int sequence, int positionMs)
            {
                using var result = await Post(learner, path + "/observe", new { playbackId, sequence, positionMs, playing = true, discontinuity = false });
                result.EnsureSuccessStatusCode();
                return await result.Content.ReadFromJsonAsync<JsonElement>();
            }
            await Observe(1, 0);
            clock.Now = clock.Now.AddSeconds(4);
            Assert.False((await Observe(2, 3999)).GetProperty("completed").GetBoolean());
            clock.Now = clock.Now.AddMilliseconds(1);
            Assert.True((await Observe(3, 4000)).GetProperty("completed").GetBoolean());
            await Observe(3, 4000);
            var metadata = await learner.GetFromJsonAsync<JsonElement>(path);
            Assert.Equal(4000, metadata.GetProperty("watchedMs").GetInt32());
            var closed = await Post(owner, $"/api/admin/videos/{videoId}/availability", new { availableUntil = clock.Now });
            closed.EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.NotFound, (await learner.GetAsync(path + "/media")).StatusCode);
            var award = await db.Set<PointAward>().SingleAsync(row => row.VideoId == videoId);
            Assert.Equal((student.Id, 10), (award.UserId, award.Points));
        }
        finally
        {
            await db.Set<PointAward>().Where(row => row.VideoId == videoId).ExecuteDeleteAsync();
            await db.Set<VideoView>().Where(row => row.VideoId == videoId).ExecuteDeleteAsync();
            await db.Set<LearningVideo>().Where(row => row.Id == videoId).ExecuteDeleteAsync();
        }
    }
}
