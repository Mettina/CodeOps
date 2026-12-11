using AddisEats.Api.Errors;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected ObjectResult Fail(int status, string code, string title, string detail)
        => ApiProblems.Create(status, code, title, detail, Request.Path.ToString());

    protected ObjectResult FailValidation()
        => ApiProblems.Validation(ModelState, Request.Path.ToString());
}
