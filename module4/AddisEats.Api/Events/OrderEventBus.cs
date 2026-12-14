using System.Threading.Channels;

namespace AddisEats.Api.Events;

public sealed class OrderEventBus : IOrderEventBus
{
    public const int Capacity = 1000;

    private readonly Channel<IBackgroundJob> _channel =
        Channel.CreateBounded<IBackgroundJob>(new BoundedChannelOptions(Capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public ChannelReader<IBackgroundJob> Reader => _channel.Reader;

    public ValueTask RaiseAsync(INotificationEvent eventData)
        => EnqueueAsync(new NotificationEventJob(eventData));

    public ValueTask EnqueueAsync(IBackgroundJob job, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(job, cancellationToken);

    public void Complete() => _channel.Writer.TryComplete();
}
