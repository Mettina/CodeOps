using System.Threading.Channels;

namespace AddisEats.Api.Events;

public sealed class OrderEventBus : IOrderEventBus
{
    private readonly Channel<INotificationEvent> _channel =
        Channel.CreateUnbounded<INotificationEvent>(new UnboundedChannelOptions
        {
            SingleReader = false,
            SingleWriter = false
        });

    public ChannelReader<INotificationEvent> Reader => _channel.Reader;

    public void Raise(INotificationEvent eventData)
    {
        if (!_channel.Writer.TryWrite(eventData))
            throw new InvalidOperationException("The order notification event queue is unavailable.");
    }
}
