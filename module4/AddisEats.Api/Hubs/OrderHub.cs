using AddisEats.Api.Authorization;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

[Authorize]
public sealed class OrderHub : Hub
{
    private readonly IOrderService _orders;
    private readonly IAuthorizationService _authorization;

    public OrderHub(IOrderService orders, IAuthorizationService authorization)
    {
        _orders = orders;
        _authorization = authorization;
    }

    public async Task Watch(int orderId)
    {
        if (orderId < 1 || Context.User?.Identity?.IsAuthenticated != true)
            throw new HubException("Not permitted.");

        var result = _orders.GetById(orderId);
        if (!result.IsSuccess || result.Value is null)
            throw new HubException("Not permitted.");

        var authorization = await _authorization.AuthorizeAsync(
            Context.User,
            result.Value,
            OrderOperations.Read);
        if (!authorization.Succeeded)
            throw new HubException("Not permitted.");

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            OrderHubProtocol.GroupForOrder(orderId),
            Context.ConnectionAborted);
    }
}
