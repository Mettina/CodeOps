using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AddisEats.Api.Errors;

public static class ApiProblems
{
    private const string ProblemJson = "application/problem+json";

    // The one error shape: ProblemDetails + "code" (for machines) + "traceId" (for support).
    public static ProblemDetails Build(int status, string code, string title, string detail, HttpContext http)
    {
        var problem = new ProblemDetails
        {
            Type = TypeFor(code),
            Title = title,
            Status = status,
            Detail = detail,
            Instance = (http.Request.PathBase + http.Request.Path).ToString()
        };
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = http.TraceIdentifier;
        return problem;
    }

    public static ObjectResult Create(int status, string code, string title, string detail, HttpContext http)
        => new ObjectResult(Build(status, code, title, detail, http))
        {
            StatusCode = status,
            ContentTypes = { ProblemJson }
        };

    public static ObjectResult Validation(ModelStateDictionary modelState, HttpContext http)
    {
        var problem = new ValidationProblemDetails(modelState)
        {
            Type = TypeFor(ErrorCodes.ValidationFailed),
            Title = "One or more validation errors occurred.",
            Status = StatusCodes.Status400BadRequest,
            Instance = http.Request.Path.ToString()
        };
        problem.Extensions["code"] = ErrorCodes.ValidationFailed;
        problem.Extensions["traceId"] = http.TraceIdentifier;
        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { ProblemJson }
        };
    }

    private static string TypeFor(string code)
        => $"https://addiseats.et/errors/{code.ToLowerInvariant().Replace('_', '-')}";
}
