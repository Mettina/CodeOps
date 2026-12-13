namespace AddisEats.Api.Models;

public class Restaurant
{
    public int Id { get; init; }
    public string Name { get; set; } = "";
    public string Area { get; set; } = "";
    public decimal DeliveryFeeEtb { get; set; }
    public bool IsActive { get; set; } = true;
    public string OwnerPhone { get; set; } = "";
    public int? OwnerUserId { get; set; }
    public decimal CommissionRate { get; set; }

    // Opening hours in Addis Ababa time. Open all day unless a restaurant says otherwise.
    public TimeOnly OpensAt { get; set; } = TimeOnly.MinValue;
    public TimeOnly ClosesAt { get; set; } = TimeOnly.MaxValue;

    public bool IsOpenAt(TimeOnly time)
        => OpensAt <= ClosesAt
            ? time >= OpensAt && time <= ClosesAt
            : time >= OpensAt || time <= ClosesAt;   // opens before midnight, closes after
}
