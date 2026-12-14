using AddisEats.Api.Events;
using AddisEats.Api.Ai;
using AddisEats.Api.Data;

namespace AddisEats.Api.Notifications;

public sealed class NotificationWorker : BackgroundService
{
    private readonly OrderEventBus _events;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationWorker> _log;
    private readonly NotificationDeadLetterStore _deadLetters;
    private readonly ComplaintStore _complaints;

    public NotificationWorker(
        OrderEventBus events,
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationWorker> log,
        NotificationDeadLetterStore deadLetters,
        ComplaintStore complaints)
    {
        _events = events;
        _scopeFactory = scopeFactory;
        _log = log;
        _deadLetters = deadLetters;
        _complaints = complaints;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (INotificationEvent notificationEvent in _events.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using IServiceScope scope = _scopeFactory.CreateScope();
                if (notificationEvent is ComplaintRaised complaintRaised)
                {
                    ComplaintClassificationHandler handler =
                        scope.ServiceProvider.GetRequiredService<ComplaintClassificationHandler>();
                    await handler.HandleAsync(complaintRaised, stoppingToken);
                }
                else
                {
                    OrderNotificationEventHandler handler =
                        scope.ServiceProvider.GetRequiredService<OrderNotificationEventHandler>();
                    await handler.HandleAsync(notificationEvent, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (notificationEvent is ComplaintRaised complaintRaised)
                {
                    _complaints.SetFallback(complaintRaised.ComplaintId);
                    _log.LogError(
                        "Complaint classification failed for complaint {ComplaintId}, correlation {CorrelationId}: {ErrorType}",
                        complaintRaised.ComplaintId,
                        complaintRaised.CorrelationId,
                        ex.GetType().Name);
                    continue;
                }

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
