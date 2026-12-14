using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Reconexao.Api;
using Xunit;
namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BoundExerciseUsesPublishedCatalogAndPreservesHistory(bool boundToLesson)
    {
        using var owner = Client(); using var learner = Client(); await Login(owner, admin); await Login(learner, student);
        await Initial(owner, clock.Now.AddMinutes(-1));
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/learning/access/manual", new { requestId = Guid.NewGuid(), email = student.Email, reason = "Fixture exercício" })).StatusCode);
        var moduleId = await AddModule(owner, 1, true); Guid? lessonId = null;
        async Task SaveModule(bool published) => Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/catalog/modules", new { id = moduleId, level = 1, title = "Fixture exercício", position = 0, published })).StatusCode);
        async Task<HttpResponseMessage> SaveLesson(bool archived) => await Post(owner, "/api/admin/catalog/lessons", new { id = lessonId, moduleId, title = "Fixture aula", position = 0, published = !archived, archived });
        if (boundToLesson) lessonId = (await (await SaveLesson(false)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var content = new NativeContent("FICTICIO exercício", "Somente Test", true, [new NativeQuestion("q1", "FICTICIO", "short", true, [])]);
        var create = await Post(owner, "/api/admin/native-forms", new NativeFormInput("native-bound-" + Guid.NewGuid().ToString("N"), "common", content, ModuleId: boundToLesson ? null : moduleId, LessonId: lessonId));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode); var form = await create.Content.ReadFromJsonAsync<JsonElement>(); var id = form.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, $"/api/admin/native-forms/{id}/publish", new { revision = 1 })).StatusCode);
        var route = $"/api/student/native-forms/{id}";
        var catalog = await learner.GetFromJsonAsync<JsonElement>("/api/student/catalog");
        Assert.Contains(catalog.GetProperty("nativeExercises").EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        await SaveModule(false);
        Assert.Equal(HttpStatusCode.Forbidden, (await learner.GetAsync(route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Post(learner, route + "/submit", new NativeAnswerInput(0, new() { ["q1"] = ["FICTICIO"] }))).StatusCode);
        await SaveModule(true);
        Assert.Equal(HttpStatusCode.OK, (await Post(learner, route + "/submit", new NativeAnswerInput(0, new() { ["q1"] = ["FICTICIO"] }))).StatusCode);
        var fact = Assert.Single(await Facts(), x => x.ActivityId == form.GetProperty("activityId").GetString());
        var points = (await learner.GetFromJsonAsync<JsonElement>("/api/pontos/meus")).GetRawText();
        foreach (var published in new[] { false, true, false, true })
        {
            await SaveModule(published);
            var preserved = Assert.Single(await Facts(), x => x.Id == fact.Id);
            Assert.Equal((fact.NativeSubmissionId, fact.AcceptedAt), (preserved.NativeSubmissionId, preserved.AcceptedAt));
            Assert.Equal(points, (await learner.GetFromJsonAsync<JsonElement>("/api/pontos/meus")).GetRawText());
            var visible = await learner.GetFromJsonAsync<JsonElement>("/api/student/catalog");
            Assert.Equal(published, visible.GetProperty("nativeExercises").EnumerateArray().Any(x => x.GetProperty("id").GetGuid() == id));
        }
        if (boundToLesson) foreach (var archived in new[] { true, false })
        {
            Assert.Equal(HttpStatusCode.OK, (await SaveLesson(archived)).StatusCode);
            var visible = await learner.GetFromJsonAsync<JsonElement>("/api/student/catalog");
            Assert.Equal(!archived, visible.GetProperty("nativeExercises").EnumerateArray().Any(x => x.GetProperty("id").GetGuid() == id));
            Assert.Equal(points, (await learner.GetFromJsonAsync<JsonElement>("/api/pontos/meus")).GetRawText());
        }
    }
}
