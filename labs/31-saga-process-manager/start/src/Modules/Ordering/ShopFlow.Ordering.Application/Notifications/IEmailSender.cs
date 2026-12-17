namespace ShopFlow.Ordering.Application.Notifications;

/// <summary>Port: Application needs to send e-mails; Infrastructure decides how (SMTP, SendGrid, a fake for tests).</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}
