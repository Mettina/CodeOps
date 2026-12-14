using AddisEats.Api.Events;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

public sealed class OrderStatusHubNotifier
{
    private readonly IHubContext<OrderHub> _hub;

    public OrderStatusHubNotifier(IHubContext<OrderHub> hub) => _hub = hub;

    public Task SendAsync(OrderStatusChanged status, CancellationToken cancellationToken)
        => _hub.Clients
            .Group(OrderHubProtocol.GroupForOrder(status.OrderId))
            .SendAsync(
                OrderHubProtocol.StatusChanged,
                new OrderStatusUpdate(status.OrderId, status.Status),
                cancellationToken);
}
