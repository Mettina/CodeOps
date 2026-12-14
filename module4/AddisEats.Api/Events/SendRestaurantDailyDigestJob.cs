namespace AddisEats.Api.Events;

public sealed record SendRestaurantDailyDigestJob(DateOnly AddisDate) : IBackgroundJob;
