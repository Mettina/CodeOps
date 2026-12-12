using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models.Dtos;

// Nullable on purpose: a missing "status" must be distinguishable from a real value.
public class UpdateOrderStatusRequest
{
    /// <summary>The new status.</summary>
    /// <example>Preparing</example>
    [Required(ErrorMessage = "A status is required.")]
    public OrderStatus? Status { get; set; }
}
