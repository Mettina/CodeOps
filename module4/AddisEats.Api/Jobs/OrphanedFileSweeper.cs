using System.Threading.Channels;
using AddisEats.Api.Events;

namespace AddisEats.Api.Jobs;

public sealed class OrphanedFileSweeper : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromHours(1);
    private readonly OrderEventBus _jobs;
    private readonly ILogger<OrphanedFileSweeper> _log;

    public OrphanedFileSweeper(OrderEventBus jobs, ILogger<OrphanedFileSweeper> log)
    {
        _jobs = jobs;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(SweepInterval, stoppingToken);
                await _jobs.EnqueueAsync(new SweepOrphanedFilesJob(), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (ChannelClosedException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _log.LogError(
                    "Could not schedule orphaned-file sweep: {ErrorType}",
                    exception.GetType().Name);
            }
        }
    }
}
