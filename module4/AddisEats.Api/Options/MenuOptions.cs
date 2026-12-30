using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Options;

public class MenuOptions : IValidatableObject
{
    public const string SectionName = "Menu";

    public int DefaultPageSize { get; set; } = 5;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DefaultPageSize is < 1 or > 100)
            yield return new ValidationResult(
                "DefaultPageSize must be between 1 and 100.",
                [nameof(DefaultPageSize)]);
    }
}