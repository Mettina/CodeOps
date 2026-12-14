namespace AddisEats.Api.Notifications;

public static class NotificationFormatting
{
    public static string FormatEtb(decimal amount)
        => amount.ToString("N2", System.Globalization.CultureInfo.InvariantCulture) + " ETB";

    public static string FormatAddisTime(DateTime utc)
    {
        TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        return local.ToString("HH:mm, d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static string OrderReference(DateTime utc, int orderId)
    {
        TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        return $"AE-{local:yyyy}-{orderId:D4}";
    }

    public static string StripControlCharacters(string value)
        => new(value.Where(ch => !char.IsControl(ch)).ToArray());

    public static string NormalizeEthiopianMobile(string? mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            return "";

        string digits = new(mobile.Where(char.IsDigit).ToArray());
        if (digits.StartsWith("251", StringComparison.Ordinal))
            return "+" + digits;
        if (digits.StartsWith('0'))
            return "+251" + digits[1..];
        return "+251" + digits;
    }
}
