namespace AddisEats.Api.Events;

public interface IOrderEventBus
{
    void Raise(INotificationEvent eventData);
}
