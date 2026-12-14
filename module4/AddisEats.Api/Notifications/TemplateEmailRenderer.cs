using System.Net;
using System.Text.RegularExpressions;

namespace AddisEats.Api.Notifications;

public sealed class TemplateEmailRenderer : IEmailTemplateRenderer
{
    private static readonly Regex Markup = new(
        @"(?is)<(script|style)\b[^>]*>.*?</\1\s*>|<[^>]*>",
        RegexOptions.Compiled);
    private readonly string _templateDirectory;

    public TemplateEmailRenderer(IWebHostEnvironment environment)
        : this(Path.Combine(environment.ContentRootPath, "Templates"))
    {
    }

    public TemplateEmailRenderer(string templateDirectory)
        => _templateDirectory = templateDirectory;

    public (string HtmlBody, string TextBody) RenderOrderConfirmed(
        string customerName,
        string orderReference,
        string restaurantName,
        string area,
        string totalEtb,
        string localTime)
    {
        string safeName = Encode(customerName);
        string safeReference = Encode(orderReference);
        string safeRestaurant = Encode(restaurantName);
        string safeArea = Encode(area);
        string safeTotal = Encode(totalEtb);
        string safeTime = Encode(localTime);

        string html = File.ReadAllText(Path.Combine(_templateDirectory, "order-confirmed.en.html"));
        html = html
            .Replace("{{CustomerName}}", safeName, StringComparison.Ordinal)
            .Replace("{{OrderReference}}", safeReference, StringComparison.Ordinal)
            .Replace("{{RestaurantName}}", safeRestaurant, StringComparison.Ordinal)
            .Replace("{{Area}}", safeArea, StringComparison.Ordinal)
            .Replace("{{TotalEtb}}", safeTotal, StringComparison.Ordinal)
            .Replace("{{LocalTime}}", safeTime, StringComparison.Ordinal);

        string text = File.ReadAllText(Path.Combine(_templateDirectory, "order-confirmed.en.txt"));
        text = text
            .Replace("{{CustomerName}}", CleanText(customerName), StringComparison.Ordinal)
            .Replace("{{OrderReference}}", CleanText(orderReference), StringComparison.Ordinal)
            .Replace("{{RestaurantName}}", CleanText(restaurantName), StringComparison.Ordinal)
            .Replace("{{Area}}", CleanText(area), StringComparison.Ordinal)
            .Replace("{{TotalEtb}}", CleanText(totalEtb), StringComparison.Ordinal)
            .Replace("{{LocalTime}}", CleanText(localTime), StringComparison.Ordinal);

        return (html, text);
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(Clean(value));

    private static string CleanText(string value)
        => NotificationFormatting.StripControlCharacters(Markup.Replace(value, ""));

    private static string Clean(string value)
        => NotificationFormatting.StripControlCharacters(value);
}
