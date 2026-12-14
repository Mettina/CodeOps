using AddisEats.Api.Events;
using AddisEats.Api.Auth;
using AddisEats.Api.Models;
using AddisEats.Api.Services;
using AddisEats.Api.Hubs;
using System.Net;

namespace AddisEats.Api.Notifications;

public sealed class OrderNotificationEventHandler
{
    private readonly IEmailTemplateRenderer _templates;
    private readonly NotificationDispatcher _dispatcher;
    private readonly IOrderService _orders;
    private readonly IRestaurantService _restaurants;
    private readonly AuthStore _users;
    private readonly OrderStatusHubNotifier _statusHub;
    private readonly ILogger<OrderNotificationEventHandler> _log;

    public OrderNotificationEventHandler(
        IEmailTemplateRenderer templates,
        NotificationDispatcher dispatcher,
        IOrderService orders,
        IRestaurantService restaurants,
        AuthStore users,
        OrderStatusHubNotifier statusHub,
        ILogger<OrderNotificationEventHandler> log)
    {
        _templates = templates;
        _dispatcher = dispatcher;
        _orders = orders;
        _restaurants = restaurants;
        _users = users;
        _statusHub = statusHub;
        _log = log;
    }

    public Task HandleAsync(INotificationEvent notificationEvent, CancellationToken ct)
        => notificationEvent switch
        {
            OrderPlaced placed => HandleOrderPlacedAsync(placed, ct),
            CourierAssigned assigned => HandleCourierAssignedAsync(assigned, ct),
            OrderCancelled cancelled => HandleOrderCancelledAsync(cancelled, ct),
            OrderStatusChanged changed => HandleOrderStatusChangedAsync(changed, ct),
            _ => Task.CompletedTask
        };

    private async Task HandleOrderPlacedAsync(OrderPlaced order, CancellationToken ct)
    {
        OrderContext context = GetOrderContext(order.OrderId);
        Order data = context.Order;
        string reference = NotificationFormatting.OrderReference(data.PlacedOnUtc, data.Id);
        string total = NotificationFormatting.FormatEtb(data.TotalEtb);
        string when = NotificationFormatting.FormatAddisTime(data.PlacedOnUtc);
        var (html, text) = _templates.RenderOrderConfirmed(
            context.Customer.Name,
            reference,
            context.Restaurant.Name,
            data.Area,
            total,
            when);

        await SendAsync(
            "OrderPlaced",
            context.Customer,
            "Your Addis Eats order is confirmed",
            text,
            $"order-placed:{order.OrderId}:customer:email",
            order.CorrelationId,
            "email",
            html,
            ct);
        await SendAsync(
            "OrderPlaced",
            context.Customer,
            "Your Addis Eats order is confirmed",
            $"Addis Eats: order {reference} confirmed. {context.Restaurant.Name}, {total}.",
            $"order-placed:{order.OrderId}:customer:sms",
            order.CorrelationId,
            "sms",
            null,
            ct);

        string restaurantText = $"Order {reference} was placed. Total: {total}. Delivery area: {data.Area}.";
        await SendAsync(
            "OrderPlaced",
            context.RestaurantOwner,
            "An Addis Eats order was placed",
            restaurantText,
            $"order-placed:{order.OrderId}:restaurant:email",
            order.CorrelationId,
            "email",
            Html(restaurantText),
            ct);
    }

    private async Task HandleCourierAssignedAsync(CourierAssigned order, CancellationToken ct)
    {
        OrderContext context = GetOrderContext(order.OrderId);
        Order data = context.Order;
        Recipient courier = context.Courier
            ?? throw new InvalidOperationException($"Courier for order {order.OrderId} could not be loaded.");
        string reference = NotificationFormatting.OrderReference(data.PlacedOnUtc, data.Id);
        string total = NotificationFormatting.FormatEtb(data.TotalEtb);
        await SendAsync(
            "CourierAssigned",
            context.Customer,
            "Your Addis Eats courier is assigned",
            $"Addis Eats: courier assigned to order {reference}.",
            $"courier-assigned:{order.OrderId}:customer:sms",
            order.CorrelationId,
            "sms",
            null,
            ct,
            "CourierAssigned");
        await SendAsync(
            "CourierAssigned",
            courier,
            "New Addis Eats delivery assigned",
            $"Addis Eats: delivery {reference} from {context.Restaurant.Name}, {data.Area}. Total {total}.",
            $"courier-assigned:{order.OrderId}:courier:sms",
            order.CorrelationId,
            "sms",
            null,
            ct,
            "CourierAssigned");
    }

    private async Task HandleOrderCancelledAsync(OrderCancelled order, CancellationToken ct)
    {
        OrderContext context = GetOrderContext(order.OrderId);
        Order data = context.Order;
        string reference = NotificationFormatting.OrderReference(data.PlacedOnUtc, data.Id);
        string customerText = $"Your Addis Eats order {reference} has been cancelled.";
        await SendAsync(
            "OrderCancelled",
            context.Customer,
            "An Addis Eats order update",
            customerText,
            $"order-cancelled:{order.OrderId}:customer:email",
            order.CorrelationId,
            "email",
            Html(customerText),
            ct);

        string restaurantText = $"Order {reference} has been cancelled.";
        await SendAsync(
            "OrderCancelled",
            context.RestaurantOwner,
            "An Addis Eats order update",
            restaurantText,
            $"order-cancelled:{order.OrderId}:restaurant:email",
            order.CorrelationId,
            "email",
            Html(restaurantText),
            ct);

        if (context.Courier is not null)
        {
            await SendAsync(
                "OrderCancelled",
                context.Courier,
                "An Addis Eats delivery update",
                $"Addis Eats: order {reference} was cancelled.",
                $"order-cancelled:{order.OrderId}:courier:sms",
                order.CorrelationId,
                "sms",
                null,
                ct);
        }
    }

    private async Task HandleOrderStatusChangedAsync(OrderStatusChanged order, CancellationToken ct)
    {
        try
        {
            await _statusHub.SendAsync(order, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _log.LogWarning(
                "Live status update failed for order {OrderId}, correlation {CorrelationId}: {ErrorType}",
                order.OrderId,
                order.CorrelationId,
                exception.GetType().Name);
        }

        OrderContext context = GetOrderContext(order.OrderId);
        Order data = context.Order;
        string reference = NotificationFormatting.OrderReference(data.PlacedOnUtc, data.Id);
        string text = order.Kind switch
        {
            "OrderAccepted" => $"Addis Eats: order {reference} was accepted by {context.Restaurant.Name}.",
            "OutForDelivery" => $"Addis Eats: order {reference} is out for delivery to {data.Area}.",
            _ => ""
        };
        if (text.Length == 0)
            return;

        await SendAsync(
            order.Kind,
            context.Customer,
            "An Addis Eats order update",
            text,
            $"order-status:{order.OrderId}:{order.Status}:customer:sms",
            order.CorrelationId,
            "sms",
            null,
            ct);
    }

    private Task SendAsync(
        string kind,
        Recipient recipient,
        string subject,
        string textBody,
        string idempotencyKey,
        string correlationId,
        string channel,
        string? htmlBody,
        CancellationToken ct,
        string? preferenceKind = null)
    {
        var notification = new Notification(
            kind,
            recipient,
            NotificationFormatting.StripControlCharacters(subject),
            textBody,
            idempotencyKey,
            htmlBody,
            correlationId,
            channel,
            preferenceKind);
        return _dispatcher.DispatchAsync(notification, ct);
    }

    private OrderContext GetOrderContext(int orderId)
    {
        var result = _orders.GetById(orderId);
        if (!result.IsSuccess)
            throw new InvalidOperationException($"Could not load order {orderId} for notification.");

        Order order = result.Value!;
        var restaurantResult = _restaurants.GetById(order.RestaurantId);
        if (!restaurantResult.IsSuccess)
            throw new InvalidOperationException($"Could not load restaurant for order {orderId} notification.");

        Restaurant restaurant = restaurantResult.Value!;
        User? customer = _users.FindById(order.CustomerId);
        User? owner = restaurant.OwnerUserId is int ownerId ? _users.FindById(ownerId) : null;
        User? courier = order.CourierUserId is int courierId ? _users.FindById(courierId) : null;

        return new OrderContext(
            order,
            restaurant,
            ToRecipient(customer, order.CustomerId),
            ToRecipient(owner, restaurant.OwnerUserId ?? 0),
            courier is null ? null : ToRecipient(courier, courier.Id));
    }

    private static Recipient ToRecipient(User? user, int fallbackUserId)
        => new(
            user?.Id ?? fallbackUserId,
            user?.FullName ?? "Addis Eats customer",
            user?.Email,
            user?.MobileNumber);

    private static string Html(string text)
        => $"<html><body><p>{WebUtility.HtmlEncode(NotificationFormatting.StripControlCharacters(text))}</p></body></html>";

    private sealed record OrderContext(
        Order Order,
        Restaurant Restaurant,
        Recipient Customer,
        Recipient RestaurantOwner,
        Recipient? Courier);
}
