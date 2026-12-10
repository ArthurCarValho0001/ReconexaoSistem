using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reconexao.Api;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests
{
    [Fact]
    public async Task AdminReadsItsOperationsAndPersistedNoticeCanBeUnpublished()
    {
        using var owner = Client();
        await Login(owner, admin);
        foreach (var route in new[] { "/api/admin/catalog", "/api/admin/events", "/api/admin/notifications",
                     "/api/admin/renewal-price", "/api/admin/students?search=" + Uri.EscapeDataString(student.Email!),
                     "/api/admin/learning/access?email=" + Uri.EscapeDataString(student.Email!) })
        {
            using var result = await owner.GetAsync(route);
            Assert.Equal(HttpStatusCode.OK, result.StatusCode);
            Assert.Equal("application/json", result.Content.Headers.ContentType?.MediaType);
        }
        foreach (var action in new[] { "process", "retry" })
        {
            using var result = await Post(owner, "/api/admin/notifications/" + action, new { });
            result.EnsureSuccessStatusCode();
            Assert.True((await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("processed").GetInt32() >= 0);
        }
        const string notices = "/api/admin/events/notices";
        using var invalid = await Post(owner, notices, new { title = "", text = "", published = true });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var created = await Post(owner, notices, new { title = "Aviso fictício", text = "Teste", published = true });
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        try
        {
            using var change = await Post(owner, notices, new { id, title = "Aviso fictício", text = "Alterado", published = false });
            change.EnsureSuccessStatusCode();
            var events = await owner.GetFromJsonAsync<JsonElement>("/api/admin/events");
            var notice = events.GetProperty("notices").EnumerateArray().Single(row => row.GetProperty("id").GetGuid() == id);
            Assert.False(notice.GetProperty("published").GetBoolean());
            Assert.Equal("Alterado", notice.GetProperty("text").GetString());
        }
        finally
        {
            using var scope = factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<FoundationDbContext>().Set<LearningNotice>().Where(row => row.Id == id).ExecuteDeleteAsync();
        }
    }
}
