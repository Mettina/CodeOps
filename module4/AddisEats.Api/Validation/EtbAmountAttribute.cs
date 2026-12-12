using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Validation;

public sealed class EtbAmountAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;   // [Required] owns "missing"
        }

        if (value is not decimal amount)
        {
            return new ValidationResult("Enter an amount in ETB.");
        }

        if (amount <= 0m)
        {
            return new ValidationResult("The amount must be above zero.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            return new ValidationResult("Use at most two decimal places, for example 480.50.");
        }

        return ValidationResult.Success;
    }
}
