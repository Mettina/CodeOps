using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models.Dtos;

public sealed class CreateComplaintRequest : IValidatableObject
{
    [Required]
    [StringLength(2000, MinimumLength = 3)]
    public string Text { get; init; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            yield return new ValidationResult(
                "Complaint text must not be blank.",
                [nameof(Text)]);
        }
    }
}
