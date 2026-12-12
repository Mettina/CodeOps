namespace AddisEats.Api.Models.Dtos;

public record OrderLineDto(int MenuItemId, string Name, int Qty, decimal UnitPriceEtb, decimal LineTotalEtb);

public record OrderDto(
    int Id,
    int RestaurantId,
    string Area,
    IReadOnlyList<OrderLineDto> Items,
    decimal SubtotalEtb,
    decimal DeliveryFeeEtb,
    decimal TotalEtb,
    OrderStatus Status,
    DateTime? ScheduledFor);
