namespace AddisEats.Api.Notifications;

public sealed record NotificationDeadLetter(
    string Channel,
    string NotificationKind,
    string IdempotencyKey,
    string ErrorCode,
    DateTime FailedAtUtc,
    string CorrelationId);
