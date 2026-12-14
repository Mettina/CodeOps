using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

public sealed class DisabledAiClient : IAiClient
{
    public Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken ct)
        => Task.FromResult(Result<Classification>.Ok(
            new Classification(ComplaintCategory.Other, 0, IsFallback: true)));
}
