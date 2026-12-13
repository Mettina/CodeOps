using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace AddisEats.Api.Controllers;

// DAY 58, EXERCISE 7: a deliberate crash. The exception message below must never reach the client.
[ApiController]
[Tags("Lab")]
[Route("api/v1/lab/errors")]
[Authorize]
public class ErrorLabController : ControllerBase
{
    /// <summary>Lab: crashes on purpose.</summary>
    [HttpGet("boom")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Boom()
        => throw new InvalidOperationException("SECRET: Server=db01;Password=hunter2 must never be shown");
}
