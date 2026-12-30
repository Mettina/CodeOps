using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Ai;

public sealed class AiOptions : IValidatableObject
{
    public const string SectionName = "Ai";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "";
    public string Model { get; set; } = "";
    public string? ApiKey { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri? uri)
            || (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                && !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            yield return new ValidationResult("BaseUrl must be an absolute HTTP or HTTPS URL.", [nameof(BaseUrl)]);
        if (string.IsNullOrWhiteSpace(Model))
            yield return new ValidationResult("Model is required.", [nameof(Model)]);
        if (Enabled && string.IsNullOrWhiteSpace(ApiKey))
            yield return new ValidationResult("ApiKey is required when Enabled is true.", [nameof(ApiKey)]);
    }
}
