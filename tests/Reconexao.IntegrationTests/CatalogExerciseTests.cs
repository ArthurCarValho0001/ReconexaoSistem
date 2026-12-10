using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BoundExerciseUsesPublishedCatalogAndPreservesHistory(bool boundToLesson)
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
        Guid? lessonId = null;
        async Task<HttpResponseMessage> SaveLesson(bool archived) => await Post(owner, "/api/admin/catalog/lessons", new {
            id = lessonId, moduleId, title = "Fixture aula", position = 0, published = !archived, archived
        });
        if (boundToLesson)
        {
            using var created = await SaveLesson(false);
            Assert.Equal(HttpStatusCode.OK, created.StatusCode);
            lessonId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }
        var exercise = await Register(owner, "common", moduleId: boundToLesson ? null : moduleId, lessonId: lessonId);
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
        var fact = Assert.Single(await Facts(), item => item.ActivityId == exercise.Activity);
        async Task<string> PointsHistory() => (await learner.GetFromJsonAsync<JsonElement>("/api/pontos/meus")).GetRawText();
        var history = await PointsHistory();
        foreach (var published in new[] { true, false, true })
        {
            using var saved = await Post(owner, "/api/admin/catalog/modules", new {
                id = moduleId, level = 1, title = "Fixture exercício", position = 0, published
            });
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            await Sync(owner, exercise.Id);
            var preserved = Assert.Single(await Facts(), item => item.ActivityId == exercise.Activity);
            Assert.Equal((fact.Id, fact.RevisionId, fact.AcceptedAt), (preserved.Id, preserved.RevisionId, preserved.AcceptedAt));
            Assert.Equal(history, await PointsHistory());
            using var open = await learner.GetAsync($"/api/student/forms/{exercise.Id}/open");
            Assert.Equal(published ? HttpStatusCode.Forbidden : HttpStatusCode.NotFound, open.StatusCode);
        }
        if (boundToLesson)
        {
            foreach (var archived in new[] { true, false })
            {
                using var changed = await SaveLesson(archived);
                Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
                var current = await learner.GetFromJsonAsync<JsonElement>("/api/student/catalog");
                Assert.Equal(!archived, current.GetProperty("exercises").EnumerateArray().Any(row => row.GetProperty("registrationId").GetGuid() == exercise.Id));
                Assert.Equal(history, await PointsHistory());
                Assert.Contains(await Facts(), item => item.Id == fact.Id && item.RevisionId == fact.RevisionId);
            }
        }
    }
}
