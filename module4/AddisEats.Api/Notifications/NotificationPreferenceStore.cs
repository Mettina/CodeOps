using System.Collections.Concurrent;

namespace AddisEats.Api.Notifications;

public sealed class NotificationPreferenceStore
{
    private readonly ConcurrentDictionary<(int UserId, string Kind), NotificationPreference> _preferences = new();

    public NotificationPreference Get(int userId, string kind)
        => _preferences.TryGetValue((userId, kind), out NotificationPreference? preference)
            ? new NotificationPreference
            {
                UserId = preference.UserId,
                Kind = preference.Kind,
                Email = preference.Email,
                Sms = preference.Sms
            }
            : new NotificationPreference { UserId = userId, Kind = kind };

    public IReadOnlyList<NotificationPreference> GetAll(int userId)
        => _preferences.Values
            .Where(preference => preference.UserId == userId)
            .Select(preference => new NotificationPreference
            {
                UserId = preference.UserId,
                Kind = preference.Kind,
                Email = preference.Email,
                Sms = preference.Sms
            })
            .OrderBy(preference => preference.Kind, StringComparer.Ordinal)
            .ToArray();

    public NotificationPreference Set(
        int userId,
        string kind,
        SetNotificationPreferenceRequest request)
    {
        var preference = new NotificationPreference
        {
            UserId = userId,
            Kind = kind,
            Email = request.Email,
            Sms = request.Sms
        };
        _preferences[(userId, kind)] = preference;
        return Get(userId, kind);
    }

    public bool IsEnabled(int userId, string kind, string channel)
    {
        NotificationPreference preference = Get(userId, kind);
        return channel switch
        {
            "email" => preference.Email,
            "sms" => preference.Sms,
            _ => false
        };
    }
}
