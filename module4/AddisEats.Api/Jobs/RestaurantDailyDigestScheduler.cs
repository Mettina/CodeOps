using System.Threading.Channels;
using AddisEats.Api.Events;

namespace AddisEats.Api.Jobs;

public sealed class RestaurantDailyDigestScheduler : BackgroundService
{
    private static readonly TimeSpan AddisOffset = TimeSpan.FromHours(3);
    private static readonly TimeOnly DigestTime = new(21, 0);
    private readonly OrderEventBus _jobs;
    private readonly ILogger<RestaurantDailyDigestScheduler> _log;

    public RestaurantDailyDigestScheduler(
        OrderEventBus jobs,
        ILogger<RestaurantDailyDigestScheduler> log)
    {
        _jobs = jobs;
        _log = log;
    }

    public static DateTimeOffset GetNextRunUtc(DateTimeOffset utcNow)
    {
        DateTimeOffset addisNow = utcNow.ToUniversalTime().ToOffset(AddisOffset);
        DateTimeOffset nextLocalRun = new(
            addisNow.Year,
            addisNow.Month,
            addisNow.Day,
            DigestTime.Hour,
            DigestTime.Minute,
            0,
            AddisOffset);

        if (nextLocalRun <= addisNow)
            nextLocalRun = nextLocalRun.AddDays(1);

        return nextLocalRun.ToUniversalTime();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
            DateTimeOffset nextRunUtc = GetNextRunUtc(nowUtc);
            TimeSpan delay = nextRunUtc - nowUtc;
            DateOnly addisDate = DateOnly.FromDateTime(nextRunUtc.ToOffset(AddisOffset).DateTime);

            try
            {
                await Task.Delay(delay, stoppingToken);
                await _jobs.EnqueueAsync(new SendRestaurantDailyDigestJob(addisDate), stoppingToken);
                _log.LogInformation("Scheduled restaurant daily digest for {AddisDate}", addisDate);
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
                    "Could not schedule restaurant daily digest: {ErrorType}",
                    exception.GetType().Name);
            }
        }
    }
}
