using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Models;

public sealed class UpdateMenuItemRequest
{
    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string Name { get; init; } = "";

    [Required]
    [StringLength(40, MinimumLength = 2)]
    public string Category { get; init; } = "";

    [EtbAmount]
    public decimal PriceEtb { get; init; }
}
