using System.Text.Json;
using System.Text.Json.Nodes;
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

    // Customer phone numbers must not end up in the logs.
    private static string Describe(object? value)
    {
        JsonNode? node = JsonSerializer.SerializeToNode(value, JsonSerializerOptions.Web);
        if (node is JsonObject obj && obj.ContainsKey("phone"))
        {
            obj["phone"] = "***";
        }
        return node?.ToJsonString() ?? "null";
    }
}
