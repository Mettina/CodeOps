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

    public OrderService(OrderStore store, IRestaurantService restaurants,
                        IRestaurantMenuService menu, IClock clock)
    {
        _store = store;
        _restaurants = restaurants;
        _menu = menu;
        _clock = clock;
    }

    // Layer 4: business rules. Each one stops at the first failure.
    public Result<Order> Place(CreateOrderRequest request)
    {
        var found = _restaurants.GetById(request.RestaurantId);
        if (!found.IsSuccess)
        {
            return Result<Order>.Fail(found.Error!);
        }

        Restaurant restaurant = found.Value!;

        TimeOnly addisNow = TimeOnly.FromDateTime(_clock.UtcNow.AddHours(AddisUtcOffsetHours));
        if (!restaurant.IsOpenAt(addisNow))
        {
            string opensAt = restaurant.OpensAt.ToString("HH':'mm");
            return Result<Order>.Fail(ErrorCodes.RestaurantClosed,
                $"{restaurant.Name} is closed right now. It opens at {opensAt}.",
                StatusCodes.Status409Conflict);
        }

        // Prices come from the menu we hold, never from the client.
        Dictionary<int, RestaurantMenuItem> menu = _menu.ForRestaurant(restaurant.Id, null)
            .ToDictionary(m => m.Id);

        var lines = new List<OrderLine>();
        foreach (OrderLineRequest line in request.Items)
        {
            if (!menu.TryGetValue(line.MenuItemId, out RestaurantMenuItem? item))
            {
                return Result<Order>.Fail(ErrorCodes.MenuItemNotInRestaurant,
                    $"Menu item {line.MenuItemId} is not on the menu of {restaurant.Name}.",
                    StatusCodes.Status422UnprocessableEntity);
            }

            lines.Add(new OrderLine(item.Id, item.Name, line.Qty, item.PriceEtb));
        }

        decimal subtotal = lines.Sum(l => l.LineTotalEtb);
        if (subtotal < MinimumOrderEtb)
        {
            return Result<Order>.Fail(ErrorCodes.AmountInvalid,
                $"The minimum order is {MinimumOrderEtb:0.00} ETB; this order is {subtotal:0.00} ETB.",
                StatusCodes.Status422UnprocessableEntity);
        }

        Order order = _store.Add(restaurant.Id, request.Area, request.Phone, lines,
                                 subtotal, restaurant.DeliveryFeeEtb, request.ScheduledFor);
        return Result<Order>.Ok(order);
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
            return Result<Order>.Fail(ErrorCodes.OrderAlreadyFinalized,
                $"Order {id} is already {existing.Status}.", StatusCodes.Status409Conflict);
        }

        return Result<Order>.Ok(_store.SetStatus(id, status)!);
    }
}
