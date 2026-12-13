using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models;

public class RestaurantQuery
{
    /// <summary>One area to filter by.</summary>
    /// <example>Bole</example>
    public string? Area { get; set; }
    /// <summary>Several areas; repeat the key.</summary>
    /// <example>["Bole", "Piassa"]</example>
    [MaxLength(10, ErrorMessage = "At most 10 areas may be supplied.")]
    public List<string> Areas { get; set; } = new();
    /// <summary>Highest delivery fee in ETB.</summary>
    /// <example>80</example>
    public decimal? MaxFeeEtb { get; set; }

    /// <summary>Page number.</summary>
    /// <example>1</example>
    [Range(1, 10000)]
    public int Page { get; set; } = 1;

    /// <summary>Items per page.</summary>
    /// <example>20</example>
    [Range(1, 100)]
    public int Limit { get; set; } = 20;
}
