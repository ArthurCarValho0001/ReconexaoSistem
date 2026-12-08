using System.Text.Json;

namespace Reconexao.Api;

public sealed record NotificationMessage(string Recipient, string Subject, string Body);
public enum NotificationReceipt { ProviderAccepted, CapturedLocally }

// An adapter must return the original outcome on replay of the same key, including after an uncertain timeout.
public interface INotificationDelivery
{
    bool Available { get; }
    Task<NotificationReceipt> Deliver(Guid key, NotificationMessage message, CancellationToken cancellation);
}

internal sealed class NotificationLocalDelivery(IHostEnvironment environment, IConfiguration configuration) : INotificationDelivery
{
    public bool Available => Auth.IsLocal(environment) && configuration["Auth:EmailAdapter"] == "Local" &&
        Path.IsPathFullyQualified(configuration["Auth:LocalEmailPath"] ?? "");

    public async Task<NotificationReceipt> Deliver(Guid key, NotificationMessage message, CancellationToken cancellation)
    {
        if (!Available || !message.Recipient.EndsWith(".test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Caixa local disponível apenas para endereços fictícios .test.");
        var directory = Path.Combine(configuration["Auth:LocalEmailPath"]!, "notifications");
        Directory.CreateDirectory(directory);
        var final = Path.Combine(directory, $"{key:N}.json");
        if (File.Exists(final)) return NotificationReceipt.CapturedLocally;
        var temporary = Path.Combine(directory, $"{key:N}.{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(new
                { adapter = "LOCAL_SIMULADO", id = key, message.Recipient, message.Subject, message.Body }), cancellation);
            try { File.Move(temporary, final, false); }
            catch (IOException) when (File.Exists(final)) { }
            return NotificationReceipt.CapturedLocally;
        }
        finally { File.Delete(temporary); }
    }
}
