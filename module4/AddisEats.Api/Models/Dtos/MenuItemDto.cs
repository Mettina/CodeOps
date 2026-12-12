namespace AddisEats.Api.Models.Dtos;

/// <summary>A dish on a restaurant menu.</summary>
public record MenuItemDto(int Id, string Name, string Category, decimal PriceEtb)
{
    /// <summary>Menu item id.</summary>
    /// <example>1</example>
    public int Id { get; init; } = Id;

    /// <summary>Dish name.</summary>
    /// <example>Doro Wat</example>
    public string Name { get; init; } = Name;

    /// <summary>Menu category.</summary>
    /// <example>Main</example>
    public string Category { get; init; } = Category;

    /// <summary>Price in ETB.</summary>
    /// <example>450.00</example>
    public decimal PriceEtb { get; init; } = PriceEtb;
}