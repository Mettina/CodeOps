namespace AddisEats.Api.Events;

public interface INotificationEvent
{
    int OrderId { get; }
    string CorrelationId { get; }
}
