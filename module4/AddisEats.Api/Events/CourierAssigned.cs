namespace AddisEats.Api.Events;

public sealed record CourierAssigned(
    int OrderId,
    string CorrelationId) : INotificationEvent;
