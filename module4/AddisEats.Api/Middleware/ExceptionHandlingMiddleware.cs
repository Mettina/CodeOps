using AddisEats.Api.Errors;

namespace AddisEats.Api.Middleware;

// Catches everything nobody else handled and answers with the same ProblemDetails shape.
// Registered FIRST in Program.cs so it wraps every other middleware.
public sealed class ExceptionHandlingMiddleware
{
	private readonly RequestDelegate _next;
	private readonly ILogger<ExceptionHandlingMiddleware> _log;

	public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> log)
	{
		_next = next;
		_log = log;
	}

	public async Task InvokeAsync(HttpContext ctx)
	{
		try
		{
			await _next(ctx);
		}
		catch (Exception ex)
		{
			// Log once, here, with everything. The client gets none of it.
			if (ex is PaymentDeclinedException declined)
			{
				_log.LogWarning("{Provider} declined a charge on {Method} {Path} (trace {TraceId})",
					declined.Provider, ctx.Request.Method, ctx.Request.Path, ctx.TraceIdentifier);
			}
			else
			{
				_log.LogError(ex, "Unhandled exception on {Method} {Path} (trace {TraceId})",
				ctx.Request.Method, ctx.Request.Path, ctx.TraceIdentifier);
			}

			if (ctx.Response.HasStarted)
			{
				throw;
			}

			var (status, code, title) = ex switch
			{
				PaymentDeclinedException => (StatusCodes.Status402PaymentRequired, ErrorCodes.PaymentDeclined, "The payment was declined."),
				UnauthorizedAccessException => (StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "You are not permitted to do this."),
				Microsoft.AspNetCore.Http.BadHttpRequestException badRequest => (
					badRequest.StatusCode,
					badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge && IsPhotoUpload(ctx)
						? ErrorCodes.FileTooLarge
						: badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge
							? "REQUEST_TOO_LARGE"
							: "INVALID_REQUEST",
					badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge
						? "The request body is too large."
						: "The request is invalid."),
				_ => (StatusCodes.Status500InternalServerError, ErrorCodes.InternalError, "An unexpected error occurred.")
			};

			// Never put ex.Message or a stack trace in the body, whatever the environment.
			var problem = ApiProblems.Build(status, code, title,
				"Quote the trace id if you contact support.", ctx);

			ctx.Response.StatusCode = status;
			await ctx.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
		}
	}

	private static bool IsPhotoUpload(HttpContext context)
	{
		string path = context.Request.Path.Value ?? "";
		return path.EndsWith("/photo", StringComparison.OrdinalIgnoreCase)
			|| path.EndsWith("/confirmation-photo", StringComparison.OrdinalIgnoreCase);
	}
}
