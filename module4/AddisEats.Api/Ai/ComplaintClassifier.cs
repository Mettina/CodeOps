using System.Security.Cryptography;
using System.Text;
using AddisEats.Api.Common;
using Microsoft.Extensions.Caching.Memory;

namespace AddisEats.Api.Ai;

public sealed class ComplaintClassifier
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(24);
    private readonly IAiClient _client;
    private readonly IMemoryCache _cache;

    public ComplaintClassifier(IAiClient client, IMemoryCache cache)
    {
        _client = client;
        _cache = cache;
    }

    public async Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken ct)
    {
        string normalized = text.Trim();
        string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
        string cacheKey = $"ai:complaint:{hash}";

        if (_cache.TryGetValue(cacheKey, out Classification? cached) && cached is not null)
        {
            return Result<Classification>.Ok(cached with
            {
                InputTokens = 0,
                OutputTokens = 0,
                IsCacheHit = true
            });
        }

        Result<Classification> result = await _client.ClassifyComplaintAsync(normalized, ct);
        if (result.IsSuccess && result.Value is { IsFallback: false } classification)
        {
            _cache.Set(
                cacheKey,
                classification,
                new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheLifetime });
        }

        return result;
    }
}
