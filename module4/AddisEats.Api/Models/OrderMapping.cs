using AddisEats.Api.Models.Dtos;

namespace AddisEats.Api.Models;

public static class OrderMapping
{
    public static OrderDto ToDto(this Order o)
        => new OrderDto(
            o.Id,
            o.RestaurantId,
            o.Area,
            o.Items.Select(i => new OrderLineDto(i.MenuItemId, i.Name, i.Qty, i.UnitPriceEtb, i.LineTotalEtb)).ToList(),
            o.SubtotalEtb,
            o.DeliveryFeeEtb,
            o.TotalEtb,
            o.Status,
            o.ScheduledFor);
}
