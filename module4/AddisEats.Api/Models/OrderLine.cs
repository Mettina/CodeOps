namespace AddisEats.Api.Models;


public record OrderLine(int MenuItemId, string Name, int Qty, decimal UnitPriceEtb)
{
    public decimal LineTotalEtb => Qty * UnitPriceEtb;
}
