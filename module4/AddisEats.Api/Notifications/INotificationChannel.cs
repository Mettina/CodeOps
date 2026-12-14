using AddisEats.Api.Common;

namespace AddisEats.Api.Notifications;

public interface INotificationChannel
{
    string Name { get; }
    bool CanHandle(Recipient recipient);
    Task<Result<string>> SendAsync(Notification notification, CancellationToken ct);
}
