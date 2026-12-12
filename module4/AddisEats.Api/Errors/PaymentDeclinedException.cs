namespace AddisEats.Api.Errors;

// Thrown when a payment provider refuses a charge. The exception middleware maps it to 402.
public sealed class PaymentDeclinedException : Exception
{
	public string Provider { get; }

	public PaymentDeclinedException(string provider)
		: base($"{provider} declined the charge.")
	{
		Provider = provider;
	}
}