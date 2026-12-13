using AddisEats.Api.Models;

namespace AddisEats.Api.Data;

public sealed class OrderStore
{
    private readonly object _lock = new();
    private readonly List<Order> _orders = new();
    private int _nextId = 91;

    public Order Add(int restaurantId, int customerId, string area, string phone, IReadOnlyList<OrderLine> items,
                     decimal subtotalEtb, decimal deliveryFeeEtb, DateTime? scheduledFor)
    {
        lock (_lock)
        {
            var order = new Order
            {
                Id = _nextId++,
                RestaurantId = restaurantId,
                CustomerId = customerId,
                Area = area,
                Phone = phone,
                Items = items,
                SubtotalEtb = subtotalEtb,
                DeliveryFeeEtb = deliveryFeeEtb,
                ScheduledFor = scheduledFor
            };
            _orders.Add(order);
            return order;
        }
    }

    public Order? Find(int id)
    {
        lock (_lock)
        {
            return _orders.FirstOrDefault(o => o.Id == id);
        }
    }

    public Order? SetStatus(int id, OrderStatus status)
    {
        lock (_lock)
        {
            Order? order = _orders.FirstOrDefault(o => o.Id == id);
            if (order is null) return null;
            order.Status = status;
            return order;
        }
    }
}
