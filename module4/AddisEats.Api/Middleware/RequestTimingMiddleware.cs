using System.Diagnostics;

namespace AddisEats.Api.Middleware;

// Logs method, path, status and duration. Warning above 1000 ms.
public sealed class RequestTimingMiddleware
{
    private const long SlowMs = 1000;

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _log;

    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> log)
    {
        _next = next;
        _log = log;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        var sw = Stopwatch.StartNew();
        bool completed = false;
        try
        {
            await _next(ctx);
            completed = true;
        }
        finally
        {
            sw.Stop();
            long ms = sw.ElapsedMilliseconds;
            LogLevel level = ms > SlowMs ? LogLevel.Warning : LogLevel.Information;

            // On an exception the final status is not set yet: the outer exception middleware decides it.
            string status = completed ? ctx.Response.StatusCode.ToString() : "exception";

            _log.Log(level, "{Method} {Path} -> {Status} in {Ms}ms",
                ctx.Request.Method, ctx.Request.PathBase + ctx.Request.Path, status, ms);
        }
    }
}
