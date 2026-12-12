using AddisEats.Api.Errors;

namespace AddisEats.Api.Middleware;

// Used only on the /admin branch. Without the right key, nothing after this runs.
public sealed class ApiKeyMiddleware
{
    public const string HeaderName = "X-Api-Key";

    private readonly RequestDelegate _next;
    private readonly string? _expectedKey;

    // IConfiguration is a singleton, so constructor injection is safe here.
    public ApiKeyMiddleware(RequestDelegate next, IConfiguration config)
    {
        _next = next;
        _expectedKey = config["Admin:ApiKey"];
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        string supplied = ctx.Request.Headers[HeaderName].ToString();

        // No configured key means nobody gets in.
        if (string.IsNullOrEmpty(_expectedKey) || supplied != _expectedKey)
        {
            var problem = ApiProblems.Build(StatusCodes.Status401Unauthorized, ErrorCodes.ApiKeyRequired,
                "A valid API key is required.", $"Send it in the {HeaderName} header.", ctx);

            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
            return; // short-circuit: next is never called
        }

        await _next(ctx);
    }
}
