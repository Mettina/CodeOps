using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Filters;

// A filter, not middleware: it needs the selected action's name and its bound arguments.
public sealed class AuditActionFilter : IActionFilter
{
    private readonly ILogger<AuditActionFilter> _log;

    public AuditActionFilter(ILogger<AuditActionFilter> log) => _log = log;

    public void OnActionExecuting(ActionExecutingContext ctx)
    {
        var args = ctx.ActionArguments.Select(a => $"{a.Key}={Describe(a.Value)}");
        _log.LogInformation("Audit: {Action} args: {Arguments}",
            ctx.ActionDescriptor.DisplayName, string.Join(", ", args));
    }

    public void OnActionExecuted(ActionExecutedContext ctx) { }

    // Logs ids, numbers, flags and enums. Text and request bodies are never written,
    // because a client can put anything in them.
    private static string Describe(object? value) => value switch
    {
        null => "null",
        int or long or decimal or bool or Enum => value.ToString()!,
        _ => $"<{value.GetType().Name}>"
    };
}
