using AddisEats.Api.Common;
using AddisEats.Api.Data;
using AddisEats.Api.Errors;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;

namespace AddisEats.Api.Services;

public sealed class OrderService : IOrderService
{
    // Business rule: the food in an order must come to at least this much, before delivery.
    public const decimal MinimumOrderEtb = 100m;

    private const int AddisUtcOffsetHours = 3;

    private readonly OrderStore _store;
    private readonly IRestaurantService _restaurants;
    private readonly IRestaurantMenuService _menu;
    private readonly IClock _clock;
    private readonly ILogger<OrderService> _log;

    public OrderService(OrderStore store, IRestaurantService restaurants,
                        IRestaurantMenuService menu, IClock clock,
                        ILogger<OrderService> log)
    {
        _store = store;
        _restaurants = restaurants;
        _menu = menu;
        _clock = clock;
        _log = log;
    }

    // Layer 4: business rules. Each one stops at the first failure.
    public Result<Order> Place(CreateOrderRequest request, int customerId)
    {
        _log.LogInformation("Placing order for restaurant {RestaurantId} with {LineCount} lines",
            request.RestaurantId, request.Items.Count);

        var found = _restaurants.GetById(request.RestaurantId);
        if (!found.IsSuccess)
        {
            return Reject(found.Error!.Code, request.RestaurantId, Result<Order>.Fail(found.Error!));
        }

        Restaurant restaurant = found.Value!;

        TimeOnly addisNow = TimeOnly.FromDateTime(_clock.UtcNow.AddHours(AddisUtcOffsetHours));
        if (!restaurant.IsOpenAt(addisNow))
        {
            string opensAt = restaurant.OpensAt.ToString("HH':'mm");
            return Reject(ErrorCodes.RestaurantClosed, request.RestaurantId, Result<Order>.Fail(ErrorCodes.RestaurantClosed,
                $"{restaurant.Name} is closed right now. It opens at {opensAt}.",
                StatusCodes.Status409Conflict));
        }

        // Prices come from the menu we hold, never from the client.
        Dictionary<int, RestaurantMenuItem> menu = _menu.ForRestaurant(restaurant.Id, null)
            .ToDictionary(m => m.Id);

        var lines = new List<OrderLine>();
        foreach (OrderLineRequest line in request.Items)
        {
            if (!menu.TryGetValue(line.MenuItemId, out RestaurantMenuItem? item))
            {
                return Reject(ErrorCodes.MenuItemNotInRestaurant, request.RestaurantId, Result<Order>.Fail(ErrorCodes.MenuItemNotInRestaurant,
                    $"Menu item {line.MenuItemId} is not on the menu of {restaurant.Name}.",
                    StatusCodes.Status422UnprocessableEntity));
            }

            lines.Add(new OrderLine(item.Id, item.Name, line.Qty, item.PriceEtb));
        }

        decimal subtotal = lines.Sum(l => l.LineTotalEtb);
        if (subtotal < MinimumOrderEtb)
        {
            return Reject(ErrorCodes.AmountInvalid, request.RestaurantId, Result<Order>.Fail(ErrorCodes.AmountInvalid,
                $"The minimum order is {MinimumOrderEtb:0.00} ETB; this order is {subtotal:0.00} ETB.",
                StatusCodes.Status422UnprocessableEntity));
        }

        Order order = _store.Add(restaurant.Id, customerId, request.Area, request.Phone, lines,
                                 subtotal, restaurant.DeliveryFeeEtb, request.ScheduledFor);
        _log.LogDebug("Order {OrderId} delivery fee {DeliveryFeeEtb} ETB", order.Id, restaurant.DeliveryFeeEtb);
        _log.LogInformation("Order {OrderId} placed for restaurant {RestaurantId}, subtotal {SubtotalEtb} ETB",
            order.Id, restaurant.Id, subtotal);
        return Result<Order>.Ok(order);
    }

    // A business rule saying no is normal traffic: Information, not Error.
    private Result<Order> Reject(string code, int restaurantId, Result<Order> result)
    {
        _log.LogInformation("Order rejected for restaurant {RestaurantId}: {Code}", restaurantId, code);
        return result;
    }

    public Result<Order> GetById(int id)
    {
        Order? order = _store.Find(id);
        return order is null
            ? Result<Order>.Fail(ErrorCodes.OrderNotFound,
                $"Order {id} does not exist.", StatusCodes.Status404NotFound)
            : Result<Order>.Ok(order);
    }

    public Result<Order> UpdateStatus(int id, OrderStatus status)
    {
        Order? existing = _store.Find(id);
        if (existing is null)
        {
            return Result<Order>.Fail(ErrorCodes.OrderNotFound,
                $"Order {id} does not exist.", StatusCodes.Status404NotFound);
        }

        // A delivered or cancelled order is finished and cannot change again.
        if (existing.Status is OrderStatus.Delivered or OrderStatus.Cancelled)
        {
            _log.LogInformation("Status change rejected for order {OrderId}: {Code}", id, ErrorCodes.OrderAlreadyFinalized);
            return Result<Order>.Fail(ErrorCodes.OrderAlreadyFinalized,
                $"Order {id} is already {existing.Status}.", StatusCodes.Status409Conflict);
        }

        Order updated = _store.SetStatus(id, status)!;
        _log.LogInformation("Order {OrderId} status changed to {Status}", id, status);
        return Result<Order>.Ok(updated);
    }
}
