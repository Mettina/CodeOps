using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

// DAY 58, EXERCISE 7: a deliberate crash. The exception message below must never reach the client.
[ApiController]
[Route("api/v1/lab/errors")]
public class ErrorLabController : ControllerBase
{
    [HttpGet("boom")]
    public IActionResult Boom()
        => throw new InvalidOperationException("SECRET: Server=db01;Password=hunter2 must never be shown");
}
