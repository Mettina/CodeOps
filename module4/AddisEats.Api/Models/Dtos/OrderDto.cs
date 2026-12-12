namespace AddisEats.Api.Models.Dtos;

/// <summary>One line of an order.</summary>
public record OrderLineDto(int MenuItemId, string Name, int Qty, decimal UnitPriceEtb, decimal LineTotalEtb)
{
    /// <summary>Menu item id.</summary>
    /// <example>1</example>
    public int MenuItemId { get; init; } = MenuItemId;

    /// <summary>Dish name.</summary>
    /// <example>Doro Wat</example>
    public string Name { get; init; } = Name;

    /// <summary>Quantity.</summary>
    /// <example>2</example>
    public int Qty { get; init; } = Qty;

    /// <summary>Price of one, in ETB.</summary>
    /// <example>450.00</example>
    public decimal UnitPriceEtb { get; init; } = UnitPriceEtb;

    /// <summary>Price of the line, in ETB.</summary>
    /// <example>900.00</example>
    public decimal LineTotalEtb { get; init; } = LineTotalEtb;
}

/// <summary>An order.</summary>
public record OrderDto(int Id, int RestaurantId, string Area, IReadOnlyList<OrderLineDto> Items, decimal SubtotalEtb, decimal DeliveryFeeEtb, decimal TotalEtb, OrderStatus Status, DateTime? ScheduledFor)
{
    /// <summary>Order id.</summary>
    /// <example>91</example>
    public int Id { get; init; } = Id;

    /// <summary>Restaurant id.</summary>
    /// <example>1</example>
    public int RestaurantId { get; init; } = RestaurantId;

    /// <summary>Delivery area.</summary>
    /// <example>Bole</example>
    public string Area { get; init; } = Area;

    /// <summary>The dishes ordered.</summary>
    /// <example>[{"menuItemId": 1, "name": "Doro Wat", "qty": 2, "unitPriceEtb": 450, "lineTotalEtb": 900}]</example>
    public IReadOnlyList<OrderLineDto> Items { get; init; } = Items;

    /// <summary>Food total in ETB.</summary>
    /// <example>900.00</example>
    public decimal SubtotalEtb { get; init; } = SubtotalEtb;

    /// <summary>Delivery fee in ETB.</summary>
    /// <example>60</example>
    public decimal DeliveryFeeEtb { get; init; } = DeliveryFeeEtb;

    /// <summary>Amount to pay in ETB.</summary>
    /// <example>960.00</example>
    public decimal TotalEtb { get; init; } = TotalEtb;

    /// <summary>Order status.</summary>
    /// <example>Placed</example>
    public OrderStatus Status { get; init; } = Status;

    /// <summary>Delivery time, if scheduled.</summary>
    /// <example>2027-01-15T12:30:00</example>
    public DateTime? ScheduledFor { get; init; } = ScheduledFor;
}
