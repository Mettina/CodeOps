namespace AddisEats.Api.Events;

public interface IOrderEventBus
{
    ValueTask RaiseAsync(INotificationEvent eventData);
}
