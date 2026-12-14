using System.Text.RegularExpressions;

namespace AddisEats.Api.Ai;

public sealed class ComplaintRedactor
{
    private static readonly Regex EthiopianPhone = new(
        @"(?<![\p{L}\d])(?:\+?251[\s().-]*[79](?:[\s().-]*\d){8}|0[79](?:[\s().-]*\d){8})(?!\d)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly Regex LabeledAddress = new(
        @"\b(?:my\s+)?(?:(?:home|delivery)\s+)?address\s*(?:is|:)\s*[^.!?\r\n]{3,120}",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly Regex NumberedStreetAddress = new(
        @"\b\d{1,5}\s+[\p{L}\d.'/-]+(?:\s+[\p{L}\d.'/-]+){0,5}\s+(?:street|st\.?|road|rd\.?|avenue|ave\.?|lane|ln\.?|kebele|woreda)\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    public string Redact(string text)
    {
        string redacted = EthiopianPhone.Replace(text, "[REDACTED_PHONE]");
        redacted = LabeledAddress.Replace(redacted, "[REDACTED_ADDRESS]");
        redacted = NumberedStreetAddress.Replace(redacted, "[REDACTED_ADDRESS]");
        return redacted;
    }
}
