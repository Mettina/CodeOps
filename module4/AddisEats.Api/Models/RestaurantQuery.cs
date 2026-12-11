using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.Models;

public class RestaurantQuery
{
    public string? Area { get; set; }
    public List<string> Areas { get; set; } = new();
    public decimal? MaxFeeEtb { get; set; }

    [Range(1, 10000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int Limit { get; set; } = 20;
}
