namespace AddisEats.Api.Notifications;

public sealed class NotificationPreference
{
    public int UserId { get; init; }
    public string Kind { get; init; } = "";
    public bool Email { get; set; } = true;
    public bool Sms { get; set; } = true;
}

public sealed record SetNotificationPreferenceRequest(bool Email, bool Sms);
