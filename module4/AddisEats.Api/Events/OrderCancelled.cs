namespace AddisEats.Api.Events;

public sealed record OrderCancelled(
    int OrderId,
    string CorrelationId) : INotificationEvent;
