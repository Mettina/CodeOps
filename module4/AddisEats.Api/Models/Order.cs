namespace AddisEats.Api.Models;

public class Order
{
    public int Id { get; init; }
    public int RestaurantId { get; init; }
    public int CustomerId { get; init; }
    public int? CourierUserId { get; set; }
    public PhotoMetadata? ConfirmationPhoto { get; set; }
    public string Area { get; init; } = "";
    public string Phone { get; init; } = "";
    public IReadOnlyList<OrderLine> Items { get; init; } = Array.Empty<OrderLine>();
    public decimal SubtotalEtb { get; init; }
    public decimal DeliveryFeeEtb { get; init; }
    public decimal TotalEtb => SubtotalEtb + DeliveryFeeEtb;
    public DateTime PlacedOnUtc { get; init; } = DateTime.UtcNow;
    public DateTime? ScheduledFor { get; init; }
    public OrderStatus Status { get; set; } = OrderStatus.Placed;
}
