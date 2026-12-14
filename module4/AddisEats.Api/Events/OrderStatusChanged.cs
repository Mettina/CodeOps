namespace AddisEats.Api.Events;

public sealed record OrderStatusChanged(
    int OrderId,
    string Kind,
    string Status,
    string CorrelationId) : INotificationEvent;
