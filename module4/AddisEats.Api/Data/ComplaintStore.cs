using AddisEats.Api.Ai;
using AddisEats.Api.Models;

namespace AddisEats.Api.Data;

public sealed class ComplaintStore
{
    private readonly object _gate = new();
    private readonly Dictionary<int, Complaint> _complaints = [];
    private int _nextId = 1;

    public Complaint Add(int orderId, string text)
    {
        lock (_gate)
        {
            var complaint = new Complaint(
                _nextId++,
                orderId,
                text,
                ComplaintCategory.Other,
                0,
                ComplaintClassificationStatus.Pending,
                DateTime.UtcNow);
            _complaints.Add(complaint.Id, complaint);
            return complaint;
        }
    }

    public Complaint? FindForOrder(int orderId, int complaintId)
    {
        lock (_gate)
            return _complaints.TryGetValue(complaintId, out Complaint? complaint)
                && complaint.OrderId == orderId
                    ? complaint
                    : null;
    }

    public bool SetClassification(int complaintId, Classification classification)
    {
        lock (_gate)
        {
            if (!_complaints.TryGetValue(complaintId, out Complaint? complaint))
                return false;

            _complaints[complaintId] = complaint with
            {
                Category = classification.Category,
                Confidence = classification.Confidence,
                ClassificationStatus = classification.IsFallback
                    ? ComplaintClassificationStatus.Fallback
                    : ComplaintClassificationStatus.Classified
            };
            return true;
        }
    }

    public bool SetFallback(int complaintId)
        => SetClassification(
            complaintId,
            new Classification(ComplaintCategory.Other, 0, IsFallback: true));
}
