namespace AddisEats.Api.Services;

/// <summary>The result of a charge.</summary>
public record PaymentResult(string Provider, string Reference, decimal AmountEtb, bool Success)
{
    /// <summary>Payment provider.</summary>
    /// <example>TeleBirr</example>
    public string Provider { get; init; } = Provider;

    /// <summary>Provider reference.</summary>
    /// <example>TB-4F9A21C7</example>
    public string Reference { get; init; } = Reference;

    /// <summary>Amount in ETB.</summary>
    /// <example>480.50</example>
    public decimal AmountEtb { get; init; } = AmountEtb;

    /// <summary>True if the charge went through.</summary>
    /// <example>true</example>
    public bool Success { get; init; } = Success;
}