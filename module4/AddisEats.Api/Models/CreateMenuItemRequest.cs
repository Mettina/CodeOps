using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Models;

public class CreateMenuItemRequest
{
    /// <summary>The restaurant that owns this menu item.</summary>
    [Range(1, int.MaxValue)]
    public int RestaurantId { get; set; }

    /// <summary>Dish name.</summary>
    /// <example>Shiro Wat</example>
    [Required(ErrorMessage = "A name is required.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "The name must be 2 to 80 characters.")]
    public string Name { get; set; } = "";

    /// <summary>Menu category.</summary>
    /// <example>Main</example>
    [Required(ErrorMessage = "A category is required.")]
    [StringLength(40, MinimumLength = 2, ErrorMessage = "The category must be 2 to 40 characters.")]
    public string Category { get; set; } = "";

    /// <summary>Price in ETB.</summary>
    /// <example>180.00</example>
    [EtbAmount]
    public decimal PriceEtb { get; set; }
}
