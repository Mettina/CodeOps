namespace AddisEats.Api.Hubs;

public static class OrderHubProtocol
{
    public const string StatusChanged = "OrderStatusChanged";

    public static string GroupForOrder(int orderId) => $"order-{orderId}";
}

public sealed record OrderStatusUpdate(int OrderId, string Status);
