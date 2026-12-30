using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Auth;

public sealed class JwtOptions : IValidatableObject
{
    public const string SectionName = "Jwt";
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";
    public string SigningKey { get; init; } = "";
    public int AccessTokenMinutes { get; init; } = 15;
    public int RefreshTokenDays { get; init; } = 14;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Issuer))
            yield return new ValidationResult("Issuer is required.", [nameof(Issuer)]);
        if (string.IsNullOrWhiteSpace(Audience))
            yield return new ValidationResult("Audience is required.", [nameof(Audience)]);
        if (string.IsNullOrWhiteSpace(SigningKey))
            yield return new ValidationResult("SigningKey is required.", [nameof(SigningKey)]);
        else if (SigningKey.Length < 32)
            yield return new ValidationResult("SigningKey must be at least 32 characters.", [nameof(SigningKey)]);
        if (AccessTokenMinutes <= 0)
            yield return new ValidationResult("AccessTokenMinutes must be greater than zero.", [nameof(AccessTokenMinutes)]);
        if (RefreshTokenDays <= 0)
            yield return new ValidationResult("RefreshTokenDays must be greater than zero.", [nameof(RefreshTokenDays)]);
    }
}
