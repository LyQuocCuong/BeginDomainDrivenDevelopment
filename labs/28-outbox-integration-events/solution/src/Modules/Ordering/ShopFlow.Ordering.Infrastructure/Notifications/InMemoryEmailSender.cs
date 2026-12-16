using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using ShopFlow.Ordering.Application.Notifications;

namespace ShopFlow.Ordering.Infrastructure.Notifications;

public sealed record SentEmail(string To, string Subject, string Body);

/// <summary>Development adapter: logs and remembers e-mails instead of sending them. Swap for SMTP/SendGrid later.</summary>
public sealed class InMemoryEmailSender(ILogger<InMemoryEmailSender>? logger = null) : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public IReadOnlyCollection<SentEmail> Sent => _sent.ToArray();

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        _sent.Enqueue(new SentEmail(to, subject, body));
        logger?.LogInformation("E-mail to {To}: {Subject}", to, subject);
        return Task.CompletedTask;
    }
}
