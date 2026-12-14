using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

public interface IAiClient
{
    Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken ct);
}
