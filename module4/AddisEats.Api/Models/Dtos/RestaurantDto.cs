namespace AddisEats.Api.Models.Dtos;

/// <summary>A restaurant.</summary>
public record RestaurantDto(int Id, string Name, string Area, decimal DeliveryFeeEtb)
{
    /// <summary>Restaurant id.</summary>
    /// <example>1</example>
    public int Id { get; init; } = Id;

    /// <summary>Restaurant name.</summary>
    /// <example>Abay Grill</example>
    public string Name { get; init; } = Name;

    /// <summary>Area in Addis Ababa.</summary>
    /// <example>Bole</example>
    public string Area { get; init; } = Area;

    /// <summary>Delivery fee in ETB.</summary>
    /// <example>60</example>
    public decimal DeliveryFeeEtb { get; init; } = DeliveryFeeEtb;
}