using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Models.Dtos;

public class CreateOrderRequest : IValidatableObject
{
    /// <summary>The restaurant to order from.</summary>
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "Choose a restaurant.")]
    public int RestaurantId { get; set; }

    /// <summary>Delivery area in Addis Ababa.</summary>
    /// <example>Bole</example>
    [Required(ErrorMessage = "A delivery area is required.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "The area must be 2 to 60 characters.")]
    public string Area { get; set; } = "";

    /// <summary>Ethiopian mobile number.</summary>
    /// <example>0911234567</example>
    [Required(ErrorMessage = "A phone number is required.")]
    [EthiopianMobile]
    public string Phone { get; set; } = "";

    /// <summary>The dishes ordered.</summary>
    /// <example>[{"menuItemId": 1, "qty": 2}]</example>
    [Required(ErrorMessage = "An order needs at least one item.")]
    [MinLength(1, ErrorMessage = "An order needs at least one item.")]
    [MaxLength(20, ErrorMessage = "An order can have at most 20 different items.")]
    public List<OrderLineRequest> Items { get; set; } = new();

    /// <summary>True to deliver at a chosen time.</summary>
    /// <example>true</example>
    public bool IsScheduled { get; set; }

    /// <summary>Delivery time. Only for scheduled orders.</summary>
    /// <example>2027-01-15T12:30:00</example>
    public DateTime? ScheduledFor { get; set; }

    // Runs only after every attribute above has passed, and sees the whole model.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsScheduled && ScheduledFor is null)
        {
            yield return new ValidationResult(
                "A delivery time is required for a scheduled order.",
                new[] { nameof(ScheduledFor) });
        }

        if (!IsScheduled && ScheduledFor is not null)
        {
            yield return new ValidationResult(
                "A delivery time can only be set when the order is scheduled.",
                new[] { nameof(ScheduledFor) });
        }
    }
}

public class OrderLineRequest
{
    /// <summary>A dish on that restaurant's menu.</summary>
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "Choose a menu item.")]
    public int MenuItemId { get; set; }

    /// <summary>How many, from 1 to 50.</summary>
    /// <example>2</example>
    [Range(1, 50, ErrorMessage = "Quantity must be between 1 and 50.")]
    public int Qty { get; set; }
}
