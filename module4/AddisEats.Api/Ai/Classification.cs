namespace AddisEats.Api.Ai;

public sealed record Classification(
    ComplaintCategory Category,
    double Confidence,
    int InputTokens = 0,
    int OutputTokens = 0,
    bool IsCacheHit = false,
    bool IsFallback = false);
