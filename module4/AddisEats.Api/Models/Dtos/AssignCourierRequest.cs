using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models.Dtos;

/// <summary>Assigns an existing courier to an order.</summary>
public sealed class AssignCourierRequest
{
    /// <summary>The user id of the courier to assign.</summary>
    [Range(1, int.MaxValue)]
    public int CourierUserId { get; init; }
}
