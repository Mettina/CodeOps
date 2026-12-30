using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Options;

public class DeliveryOptions : IValidatableObject
{
    public const string SectionName = "Delivery";

    public decimal FreeAboveEtb { get; set; }
    public decimal DefaultFeeEtb { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FreeAboveEtb < 0)
            yield return new ValidationResult(
                "FreeAboveEtb must be zero or greater.",
                [nameof(FreeAboveEtb)]);
        if (DefaultFeeEtb < 0)
            yield return new ValidationResult(
                "DefaultFeeEtb must be zero or greater.",
                [nameof(DefaultFeeEtb)]);
    }
}