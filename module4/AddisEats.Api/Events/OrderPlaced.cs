namespace AddisEats.Api.Events;

/// <summary>The fact that an order was placed.</summary>
public sealed record OrderPlaced(
    int OrderId,
    string CorrelationId) : INotificationEvent;
