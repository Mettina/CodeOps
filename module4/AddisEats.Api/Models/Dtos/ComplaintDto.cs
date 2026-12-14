using AddisEats.Api.Ai;

namespace AddisEats.Api.Models.Dtos;

public sealed record ComplaintDto(
    int Id,
    int OrderId,
    ComplaintCategory Category,
    double Confidence,
    ComplaintClassificationStatus ClassificationStatus)
{
    public static ComplaintDto From(Complaint complaint)
        => new(
            complaint.Id,
            complaint.OrderId,
            complaint.Category,
            complaint.Confidence,
            complaint.ClassificationStatus);
}
