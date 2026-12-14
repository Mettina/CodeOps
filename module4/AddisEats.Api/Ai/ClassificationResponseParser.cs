using System.Text.Json;
using AddisEats.Api.Common;
using AddisEats.Api.Errors;

namespace AddisEats.Api.Ai;

public static class ClassificationResponseParser
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static Result<Classification> Parse(string raw, int inputTokens, int outputTokens)
    {
        string? json = ExtractJsonBlock(raw);
        if (json is null)
            return Unparseable();

        ModelClassification? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<ModelClassification>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return Unparseable();
        }

        if (parsed is null)
            return Unparseable();

        ComplaintCategory? category = null;
        foreach (ComplaintCategory allowed in Enum.GetValues<ComplaintCategory>())
        {
            if (string.Equals(parsed.Category, allowed.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                category = allowed;
                break;
            }
        }

        if (category is null)
            return Unparseable();

        double confidence = parsed.Confidence is double value && double.IsFinite(value)
            ? Math.Clamp(value, 0d, 1d)
            : 0d;

        return Result<Classification>.Ok(
            new Classification(category.Value, confidence, Math.Max(0, inputTokens), Math.Max(0, outputTokens)));
    }

    private static string? ExtractJsonBlock(string raw)
    {
        int start = raw.IndexOf('{');
        int end = raw.LastIndexOf('}');
        return start < 0 || end <= start
            ? null
            : raw[start..(end + 1)];
    }

    private static Result<Classification> Unparseable()
        => Result<Classification>.Fail(
            ErrorCodes.AiUnparseable,
            "The AI provider returned an unusable classification.",
            StatusCodes.Status502BadGateway);

    private sealed class ModelClassification
    {
        public string? Category { get; init; }
        public double? Confidence { get; init; }
    }
}
