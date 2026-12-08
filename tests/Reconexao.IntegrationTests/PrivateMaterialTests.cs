using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Reconexao.IntegrationTests;

public sealed partial class EntryPolicyTests
{
    [Fact]
    public async Task DraftPdfIsPrivateAndPublishedFileCannotBeOverwritten()
    {
        using var owner = Client();
        using var learner = Client();
        await Login(owner, admin);
        await Login(learner, student);
        await Initial(owner, clock.Now.AddMinutes(-1));
        var moduleId = await AddModule(owner, 1, true);
        const string materials = "/api/admin/catalog/materials";
        using var created = await Post(owner, materials, new { moduleId, title = "PDF fictício", ebook = true, published = false });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        async Task<HttpStatusCode> Upload(HttpClient client, byte[] data)
        {
            var csrf = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{materials}/{id}/file") { Content = new ByteArrayContent(data) };
            request.Content.Headers.ContentType = new("application/pdf");
            request.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString());
            using var result = await client.SendAsync(request);
            return result.StatusCode;
        }
        var pdf = "%PDF-1.4\n%fixture\n%%EOF"u8.ToArray();
        Assert.Equal(HttpStatusCode.Forbidden, await Upload(learner, pdf));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, await Upload(owner, new byte[5000]));
        Assert.Equal(HttpStatusCode.BadRequest, await Upload(owner, "invalid"u8.ToArray()));
        Assert.Equal(HttpStatusCode.OK, await Upload(owner, pdf));
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, "/api/admin/learning/access/manual", new {
            requestId = Guid.NewGuid(), email = student.Email, reason = "Fixture PDF"
        })).StatusCode);
        var download = $"/api/student/catalog/materials/{id}/download";
        Assert.Equal(HttpStatusCode.NotFound, (await learner.GetAsync(download)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Post(owner, materials, new { id, moduleId, title = "PDF fictício", ebook = true, published = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, await Upload(owner, pdf));
        Assert.Equal(pdf, await learner.GetByteArrayAsync(download));
    }
}
