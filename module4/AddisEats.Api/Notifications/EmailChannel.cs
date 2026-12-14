using AddisEats.Api.Common;

namespace AddisEats.Api.Notifications;

public sealed class EmailChannel : INotificationChannel
{
    private readonly IEmailSender _sender;

    public EmailChannel(IEmailSender sender) => _sender = sender;

    public string Name => "email";
    public bool CanHandle(Recipient recipient) => !string.IsNullOrWhiteSpace(recipient.Email);

    public async Task<Result<string>> SendAsync(Notification notification, CancellationToken ct)
        => await _sender.SendAsync(new EmailMessage(
            notification.Recipient.Email!,
            notification.Subject,
            notification.HtmlBody ?? notification.TextBody,
            notification.TextBody,
            notification.IdempotencyKey), ct);
}
