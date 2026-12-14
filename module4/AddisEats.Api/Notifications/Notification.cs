namespace AddisEats.Api.Notifications;

public sealed record Notification(
    string Kind,
    Recipient Recipient,
    string Subject,
    string TextBody,
    string IdempotencyKey,
    string? HtmlBody = null,
    string CorrelationId = "",
    string? TargetChannel = null,
    string? PreferenceKind = null);
