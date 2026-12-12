using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace AddisEats.Api.Validation;

// Accepts 09xxxxxxxx, 07xxxxxxxx, +2519xxxxxxxx and +2517xxxxxxxx.
// Shape only: whether the number is registered with TeleBirr is a business rule (layer 4).
public sealed class EthiopianMobileAttribute : ValidationAttribute
{
    // [0-9] and \z on purpose: \d also matches other scripts' digits, and $ allows a trailing newline.
    private static readonly Regex Pattern =
        new(@"^(?:\+251|0)[79][0-9]{8}\z", RegexOptions.Compiled);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null or "")
        {
            return ValidationResult.Success;   // [Required] owns "missing"
        }

        if (value is not string s || !Pattern.IsMatch(s))
        {
            return new ValidationResult("Enter a valid Ethiopian mobile number, for example 0911234567.");
        }

        return ValidationResult.Success;
    }
}
