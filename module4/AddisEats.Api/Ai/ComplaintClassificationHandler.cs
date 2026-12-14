using AddisEats.Api.Data;
using AddisEats.Api.Events;
using AddisEats.Api.Models;

namespace AddisEats.Api.Ai;

public sealed class ComplaintClassificationHandler
{
    private readonly ComplaintStore _complaints;
    private readonly ComplaintRedactor _redactor;
    private readonly ComplaintClassifier _classifier;
    private readonly ILogger<ComplaintClassificationHandler> _log;

    public ComplaintClassificationHandler(
        ComplaintStore complaints,
        ComplaintRedactor redactor,
        ComplaintClassifier classifier,
        ILogger<ComplaintClassificationHandler> log)
    {
        _complaints = complaints;
        _redactor = redactor;
        _classifier = classifier;
        _log = log;
    }

    public async Task HandleAsync(ComplaintRaised complaintRaised, CancellationToken ct)
    {
        Complaint? complaint = _complaints.FindForOrder(complaintRaised.OrderId, complaintRaised.ComplaintId);
        if (complaint is null)
        {
            _log.LogWarning(
                "Complaint {ComplaintId} for order {OrderId} was missing during classification, correlation {CorrelationId}",
                complaintRaised.ComplaintId,
                complaintRaised.OrderId,
                complaintRaised.CorrelationId);
            return;
        }

        string redactedText = _redactor.Redact(complaint.Text);
        _log.LogInformation(
            "Complaint {ComplaintId} text length {OriginalLength}; redacted length {RedactedLength}; correlation {CorrelationId}",
            complaint.Id,
            complaint.Text.Length,
            redactedText.Length,
            complaintRaised.CorrelationId);

        var result = await _classifier.ClassifyComplaintAsync(redactedText, ct);
        if (!result.IsSuccess)
        {
            _complaints.SetFallback(complaint.Id);
            _log.LogWarning(
                "Complaint {ComplaintId} routed to Other after AI failure {ErrorCode}, correlation {CorrelationId}",
                complaint.Id,
                result.Error!.Code,
                complaintRaised.CorrelationId);
            return;
        }

        Classification classification = result.Value!;
        if (!_complaints.SetClassification(complaint.Id, classification))
        {
            _log.LogError(
                "Complaint {ComplaintId} could not be updated after classification, correlation {CorrelationId}",
                complaint.Id,
                complaintRaised.CorrelationId);
            return;
        }

        _log.LogInformation(
            "Complaint {ComplaintId} classified as {Category}; input tokens {InputTokens}; output tokens {OutputTokens}; cache hit {CacheHit}; fallback {Fallback}; correlation {CorrelationId}",
            complaint.Id,
            classification.Category,
            classification.InputTokens,
            classification.OutputTokens,
            classification.IsCacheHit,
            classification.IsFallback,
            complaintRaised.CorrelationId);
    }
}
