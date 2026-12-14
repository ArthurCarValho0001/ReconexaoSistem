using System.Security.Cryptography;
using System.Text;
namespace Reconexao.Api;

internal static class ActivityData
{
    internal static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    internal static void Audit(FoundationDbContext db, string action, string actor) =>
        db.Add(new LegacyActivityAudit { Event = action, ActorId = actor, CreatedAt = DateTimeOffset.UtcNow });
}
