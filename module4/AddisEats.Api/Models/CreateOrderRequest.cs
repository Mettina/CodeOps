using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.Models.Dtos;

public class CreateOrderRequest : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a restaurant.")]
    public int RestaurantId { get; set; }

    [Required(ErrorMessage = "A delivery area is required.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "The area must be 2 to 60 characters.")]
    public string Area { get; set; } = "";

    [Required(ErrorMessage = "A phone number is required.")]
    [EthiopianMobile]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "An order needs at least one item.")]
    [MinLength(1, ErrorMessage = "An order needs at least one item.")]
    [MaxLength(20, ErrorMessage = "An order can have at most 20 different items.")]
    public List<OrderLineRequest> Items { get; set; } = new();

    public bool IsScheduled { get; set; }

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
    [Range(1, int.MaxValue, ErrorMessage = "Choose a menu item.")]
    public int MenuItemId { get; set; }

    [Range(1, 50, ErrorMessage = "Quantity must be between 1 and 50.")]
    public int Qty { get; set; }
}
