using AddisEats.Api.Common;
using AddisEats.Api.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace AddisEats.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult Fail(int status, string code, string title, string detail)
        => ApiProblems.Create(status, code, title, detail, HttpContext);

    // Translates a failed Result from a service. The controller adds nothing of its own.
    protected ObjectResult Fail(Error error)
        => ApiProblems.Create(error.Status, error.Code, ReasonPhrases.GetReasonPhrase(error.Status), error.Message, HttpContext);

    protected ObjectResult FailValidation()
        => ApiProblems.Validation(ModelState, HttpContext);
}
