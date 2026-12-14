namespace AddisEats.Api.Events;

public sealed record NotificationEventJob(INotificationEvent Event) : IBackgroundJob;
