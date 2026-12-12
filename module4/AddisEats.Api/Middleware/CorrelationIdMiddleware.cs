namespace AddisEats.Api.Middleware;

// One id per request: in every log line, in every error body (traceId) and on the response header.
public sealed class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-Id";
    private const int MaxLength = 64;

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _log;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> log)
    {
        _next = next;
        _log = log;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        // Reuse the caller's id if it is sensible; otherwise make one.
        // The length limit stops a client from flooding the logs.
        string? incoming = ctx.Request.Headers[HeaderName].FirstOrDefault();
        string id = string.IsNullOrWhiteSpace(incoming) || incoming.Length > MaxLength
                    || !incoming.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_')
                    || incoming.All(char.IsAsciiDigit)
            ? Guid.NewGuid().ToString("N")
            : incoming;

        ctx.TraceIdentifier = id;
        ctx.Response.Headers[HeaderName] = id;

        using (_log.BeginScope("CorrelationId:{CorrelationId}", id))
        {
            await _next(ctx);
        }
    }
}
