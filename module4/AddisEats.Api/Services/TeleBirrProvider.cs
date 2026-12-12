namespace AddisEats.Api.Services;

public sealed class TeleBirrProvider : IPaymentProvider
{
    public const decimal DeclineAboveEtb = 50_000m;

    public string Name => "TeleBirr";

    public PaymentResult Charge(decimal amountEtb)
        => new(Name, "TB-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(), amountEtb, amountEtb <= DeclineAboveEtb);
}
