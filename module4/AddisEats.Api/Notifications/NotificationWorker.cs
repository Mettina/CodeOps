using AddisEats.Api.Events;
using AddisEats.Api.Ai;
using AddisEats.Api.Data;
using AddisEats.Api.Jobs;
using System.Threading.Channels;

namespace AddisEats.Api.Notifications;

public sealed class NotificationWorker : BackgroundService
{
    private readonly OrderEventBus _events;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationWorker> _log;
    private readonly NotificationDeadLetterStore _deadLetters;
    private readonly ComplaintStore _complaints;
    private readonly CancellationTokenSource _processingCancellation = new();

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

    protected override async Task ExecuteAsync(CancellationToken _)
    {
        await foreach (IBackgroundJob job in _events.Reader.ReadAllAsync(_processingCancellation.Token))
        {
            try
            {
                _processingCancellation.Token.ThrowIfCancellationRequested();
                using IServiceScope scope = _scopeFactory.CreateScope();
                switch (job)
                {
                    case NotificationEventJob { Event: ComplaintRaised complaintRaised }:
                        await scope.ServiceProvider
                            .GetRequiredService<ComplaintClassificationHandler>()
                            .HandleAsync(complaintRaised, _processingCancellation.Token);
                        break;
                    case NotificationEventJob notification:
                        await scope.ServiceProvider
                            .GetRequiredService<OrderNotificationEventHandler>()
                            .HandleAsync(notification.Event, _processingCancellation.Token);
                        break;
                    case SweepOrphanedFilesJob:
                        await scope.ServiceProvider
                            .GetRequiredService<OrphanedFileSweepHandler>()
                            .SweepAsync(_processingCancellation.Token);
                        break;
                    case SendRestaurantDailyDigestJob digest:
                        await scope.ServiceProvider
                            .GetRequiredService<RestaurantDailyDigestHandler>()
                            .SendAsync(digest.AddisDate, _processingCancellation.Token);
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown background job type {job.GetType().Name}.");
                }
            }
            catch (OperationCanceledException) when (_processingCancellation.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                if (job is NotificationEventJob { Event: ComplaintRaised complaintRaised })
                {
                    _complaints.SetFallback(complaintRaised.ComplaintId);
                    _log.LogError(
                        "Complaint classification failed for complaint {ComplaintId}, correlation {CorrelationId}: {ErrorType}",
                        complaintRaised.ComplaintId,
                        complaintRaised.CorrelationId,
                        ex.GetType().Name);
                    continue;
                }

                if (job is NotificationEventJob notification)
                {
                    _deadLetters.Add(new NotificationDeadLetter(
                        "handler",
                        notification.Event.GetType().Name,
                        $"event:{notification.Event.GetType().Name}:{notification.Event.OrderId}",
                        "NOTIFICATION_HANDLER_FAILED",
                        DateTime.UtcNow,
                        notification.Event.CorrelationId));
                }

                _log.LogError(
                    "Background job {JobType} failed: {ErrorType}",
                    job.GetType().Name,
                    ex.GetType().Name);
            }
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _events.Complete();
        return DrainQueueAsync(cancellationToken);
    }

    private async Task DrainQueueAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenRegistration registration =
            cancellationToken.Register(_processingCancellation.Cancel);
        if (ExecuteTask is Task executeTask)
        {
            try
            {
                await executeTask.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
        }

        await base.StopAsync(cancellationToken);
    }
}
