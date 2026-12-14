namespace AddisEats.Api.Notifications;

/// <summary>A notification email containing both HTML and plain-text alternatives.</summary>
public sealed record EmailMessage(
    string To,
    string Subject,
    string HtmlBody,
    string TextBody,
    string IdempotencyKey);
