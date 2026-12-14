using AddisEats.Api.Events;

namespace AddisEats.Api.Notifications;

public sealed class NotificationWorker : BackgroundService
{
    private readonly OrderEventBus _events;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationWorker> _log;
    private readonly NotificationDeadLetterStore _deadLetters;

    public NotificationWorker(
        OrderEventBus events,
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationWorker> log,
        NotificationDeadLetterStore deadLetters)
    {
        _events = events;
        _scopeFactory = scopeFactory;
        _log = log;
        _deadLetters = deadLetters;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (INotificationEvent notificationEvent in _events.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using IServiceScope scope = _scopeFactory.CreateScope();
                OrderNotificationEventHandler handler =
                    scope.ServiceProvider.GetRequiredService<OrderNotificationEventHandler>();
                await handler.HandleAsync(notificationEvent, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _deadLetters.Add(new NotificationDeadLetter(
                    "handler",
                    notificationEvent.GetType().Name,
                    $"event:{notificationEvent.GetType().Name}:{notificationEvent.OrderId}",
                    "NOTIFICATION_HANDLER_FAILED",
                    DateTime.UtcNow,
                    notificationEvent.CorrelationId));
                _log.LogError(
                    "Unhandled notification failure for order {OrderId}, correlation {CorrelationId}: {ErrorType}",
                    notificationEvent.OrderId,
                    notificationEvent.CorrelationId,
                    ex.GetType().Name);
            }
        }
    }
}
