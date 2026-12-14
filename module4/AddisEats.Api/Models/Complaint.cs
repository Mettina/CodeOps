using AddisEats.Api.Ai;

namespace AddisEats.Api.Models;

public enum ComplaintClassificationStatus
{
    Pending,
    Classified,
    Fallback
}

public sealed record Complaint(
    int Id,
    int OrderId,
    string Text,
    ComplaintCategory Category,
    double Confidence,
    ComplaintClassificationStatus ClassificationStatus,
    DateTime CreatedAtUtc);
