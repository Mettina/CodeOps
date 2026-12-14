using AddisEats.Api.Common;
using System.Collections.Concurrent;

namespace AddisEats.Api.Notifications;

public sealed class NotificationDispatcher
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationDispatcher> _log;
    private readonly NotificationDeadLetterStore _deadLetters;
    private readonly NotificationPreferenceStore _preferences;
    private readonly ConcurrentDictionary<string, byte> _completed = new();
    private static readonly HashSet<string> AlwaysSend = new(StringComparer.Ordinal)
    {
        "OrderPlaced",
        "OrderCancelled",
        "OrderAccepted",
        "OutForDelivery",
        "PaymentFailed",
        "OrderRejected"
    };

    public NotificationDispatcher(
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationDispatcher> log,
        NotificationDeadLetterStore deadLetters,
        NotificationPreferenceStore preferences)
    {
        _scopeFactory = scopeFactory;
        _log = log;
        _deadLetters = deadLetters;
        _preferences = preferences;
    }

    public async Task DispatchAsync(Notification notification, CancellationToken ct)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        IEnumerable<INotificationChannel> channels =
            scope.ServiceProvider.GetServices<INotificationChannel>();

        foreach (INotificationChannel channel in channels)
        {
            if (notification.TargetChannel is not null
                && !notification.TargetChannel.Equals(channel.Name, StringComparison.Ordinal))
                continue;

            if (!channel.CanHandle(notification.Recipient))
                continue;

            if (!AlwaysSend.Contains(notification.Kind)
                && !_preferences.IsEnabled(
                    notification.Recipient.UserId,
                    notification.PreferenceKind ?? notification.Kind,
                    channel.Name))
                continue;

            string key = $"{channel.Name}:{notification.IdempotencyKey}";
            if (!_completed.TryAdd(key, 0))
                continue;

            using IDisposable? logScope = _log.BeginScope(
                "CorrelationId:{CorrelationId}", notification.CorrelationId);
            Result<string> result = await SendWithRetryAsync(channel, notification, key, ct);
            if (result.IsSuccess)
            {
                _log.LogInformation(
                    "Notification {Kind} sent through {Channel} with provider id {ProviderId}",
                    notification.Kind, channel.Name, result.Value);
            }
            else
            {
                _completed.TryRemove(key, out _);
                _deadLetters.Add(new NotificationDeadLetter(
                    channel.Name,
                    notification.Kind,
                    notification.IdempotencyKey,
                    result.Error?.Code ?? "NOTIFICATION_FAILED",
                    DateTime.UtcNow,
                    notification.CorrelationId));
                _log.LogError(
                    "Notification {Kind} through {Channel} failed and was dead-lettered: {Code}",
                    notification.Kind, channel.Name, result.Error?.Code);
            }
        }
    }

    private async Task<Result<string>> SendWithRetryAsync(
        INotificationChannel channel,
        Notification notification,
        string key,
        CancellationToken ct)
    {
        for (int attempt = 1; attempt <= 5; attempt++)
        {
            _log.LogInformation(
                "Notification {Kind} correlation {CorrelationId} attempt {Attempt} through {Channel}",
                notification.Kind, notification.CorrelationId, attempt, channel.Name);
            try
            {
                Result<string> result = await channel.SendAsync(notification, ct);
                if (result.IsSuccess)
                    return result;

                int status = result.Error?.Status ?? 500;
                bool retryable = status is 408 or 429 || status >= 500;
                if (!retryable)
                    return result;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _log.LogWarning(
                    "Notification {Kind} correlation {CorrelationId} attempt {Attempt} through {Channel} failed with {ErrorType}",
                    notification.Kind,
                    notification.CorrelationId,
                    attempt,
                    channel.Name,
                    ex.GetType().Name);
            }

            if (attempt < 5)
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)), ct);
        }

        return Result<string>.Fail(
            "NOTIFICATION_DEAD_LETTER",
            "Notification exhausted retry attempts.",
            StatusCodes.Status503ServiceUnavailable);
    }
}
