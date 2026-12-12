using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Models;

public class CreateMenuItemRequest
{
    [Required(ErrorMessage = "A name is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "The name must be 2 to 80 characters.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "A category is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "The category must be 2 to 40 characters.")]
    public string Category { get; set; } = "";

    [EtbAmount]
    public decimal PriceEtb { get; set; }
}
