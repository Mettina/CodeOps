using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Lab")]
[Route("api/v1/lab/secret")]
[Authorize]
public class SecretController : ControllerBase
{
    /// <summary>Lab: needs the X-Demo-User header.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Get() => Ok(new { message = "You are in.", user = User.Identity?.Name });
}