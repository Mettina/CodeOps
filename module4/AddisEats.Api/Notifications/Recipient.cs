namespace AddisEats.Api.Notifications;

public sealed record Recipient(
    int UserId,
    string Name,
    string? Email,
    string? Mobile);
