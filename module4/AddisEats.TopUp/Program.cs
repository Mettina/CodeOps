using System.Globalization;

const int topUpCount = 5;
var topUps = new List<TopUp>();

Console.WriteLine("===== TELEBIRR TOP-UP CALCULATOR =====");

while (topUps.Count < topUpCount)
{
    Console.WriteLine($"\nTop-up {topUps.Count + 1} of {topUpCount}");
    string customerName = ReadRequiredText("Customer name: ");
    string network = ReadRequiredText("Network (Ethio Telecom/Safaricom): ");
    decimal amount = ReadAmount();
    topUps.Add(new TopUp(customerName, network, amount));
}

Console.WriteLine();
Console.WriteLine("Customer                 Network          Amount       Bonus      Extra       Total");
Console.WriteLine("--------------------------------------------------------------------------------------");

decimal grandTotal = 0m;

foreach (TopUp topUp in topUps)
{
    decimal bonusRate = topUp.Network.Trim().ToLowerInvariant() switch
    {
        "ethio telecom" => 0.05m,
        "safaricom" => 0.03m,
        _ => 0m
    };

    decimal bonus = topUp.Amount * bonusRate;
    decimal extra = topUp.Amount >= 1000m ? 20m : 0m;
    decimal total = topUp.Amount + bonus + extra;
    grandTotal += total;

    Console.WriteLine($"{topUp.CustomerName,-25}{topUp.Network,-18}{topUp.Amount,8:N2} ETB {bonus,8:N2} ETB {extra,8:N2} ETB {total,8:N2} ETB");
}

Console.WriteLine("--------------------------------------------------------------------------------------");
Console.WriteLine($"Grand total: {grandTotal:N2} ETB");

static string ReadRequiredText(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        string value = Console.ReadLine()?.Trim() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value;
        }
        Console.WriteLine("This value is required.");
    }
}

static decimal ReadAmount()
{
    while (true)
    {
        Console.Write("Amount in ETB (1-5000): ");
        string input = Console.ReadLine()?.Trim() ?? string.Empty;
        if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount)
            && amount > 0m
            && amount <= 5000m)
        {
            return amount;
        }
        Console.WriteLine("Enter a number greater than 0 and no more than 5,000 ETB.");
    }
}

record TopUp(string CustomerName, string Network, decimal Amount);
