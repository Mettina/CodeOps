using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AddisEats.Api.Errors;

public static class ApiProblems
{
    private const string ProblemJson = "application/problem+json";

    public static ObjectResult Create(int status, string code, string title, string detail, string path)
    {
        var problem = new ProblemDetails
        {
            Type = TypeFor(code),
            Title = title,
            Status = status,
            Detail = detail,
            Instance = path
        };
        problem.Extensions["code"] = code;
        return new ObjectResult(problem) { StatusCode = status, ContentTypes = { ProblemJson } };
    }

    public static ObjectResult Validation(ModelStateDictionary modelState, string path)
    {
        var problem = new ValidationProblemDetails(modelState)
        {
            Type = TypeFor(ErrorCodes.ValidationFailed),
            Title = "One or more validation errors occurred.",
            Status = StatusCodes.Status400BadRequest,
            Instance = path
        };
        problem.Extensions["code"] = ErrorCodes.ValidationFailed;
        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { ProblemJson }
        };
    }

    private static string TypeFor(string code)
        => $"https://addiseats.et/errors/{code.ToLowerInvariant().Replace('_', '-')}";
}
