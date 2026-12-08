using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests
{
    [Fact]
    public async Task BoundExerciseUsesPublishedModuleForOpeningAndPublicationAtSubmissionForImport()
    {
        using var owner = Client();
        using var learner = Client();
        await Login(owner, admin);
        await Login(learner, student);
        await Initial(owner, clock.Now.AddMinutes(-1));
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/learning/access/manual", new {
            requestId = Guid.NewGuid(), email = student.Email, reason = "Fixture exercício"
        })).StatusCode);
        var moduleId = await AddModule(owner, 1, true);
        var exercise = await Register(owner, "common", moduleId: moduleId);
        var catalog = await learner.GetFromJsonAsync<JsonElement>("/api/student/catalog");
        Assert.Contains(catalog.GetProperty("exercises").EnumerateArray(), item => item.GetProperty("registrationId").GetGuid() == exercise.Id);
        Assert.Equal(HttpStatusCode.OK, (await learner.GetAsync($"/api/student/forms/{exercise.Id}/open")).StatusCode);
        var submitted = DateTimeOffset.UtcNow;
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/catalog/modules", new {
            id = moduleId, level = 1, title = "Fixture exercício", position = 0, published = false
        })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await learner.GetAsync($"/api/student/forms/{exercise.Id}/open")).StatusCode);
        google.Forms[exercise.Form].Responses = [Response("eligible", googleEmail, submitted)];
        await Sync(owner, exercise.Id);
        Assert.Contains(await Facts(), fact => fact.ActivityId == exercise.Activity);
    }
}
