using AddisEats.Api.Models;

namespace AddisEats.Api.Data;

public sealed class OrderStore
{
    private readonly object _lock = new();
    private readonly List<Order> _orders = new();
    private int _nextId = 91;

    public Order Add(int restaurantId, int customerId, string area, string phone, IReadOnlyList<OrderLine> items,
                     decimal subtotalEtb, decimal deliveryFeeEtb, DateTime? scheduledFor,
                     DateTime placedOnUtc)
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
                ScheduledFor = scheduledFor,
                PlacedOnUtc = placedOnUtc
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

    public IReadOnlyList<Order> Snapshot()
    {
        lock (_lock)
            return _orders.ToArray();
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

    public Order? AssignCourier(int id, int courierUserId)
    {
        lock (_lock)
        {
            Order? order = _orders.FirstOrDefault(o => o.Id == id);
            if (order is null) return null;
            order.CourierUserId = courierUserId;
            return order;
        }
    }

    public bool SetConfirmationPhoto(int id, PhotoMetadata photo, out PhotoMetadata? previous)
    {
        lock (_lock)
        {
            Order? order = _orders.FirstOrDefault(o => o.Id == id);
            if (order is null)
            {
                previous = null;
                return false;
            }

            previous = order.ConfirmationPhoto;
            order.ConfirmationPhoto = photo;
            return true;
        }
    }
}
