namespace AddisEats.Api.Events;

public sealed record ComplaintRaised(
    int ComplaintId,
    int OrderId,
    string CorrelationId) : INotificationEvent;
