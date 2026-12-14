using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Authorize(Roles = "Customer")]
[Route("api/v1/lab/concurrency")]
public sealed class ConcurrencyLabController : ControllerBase
{
    private readonly ConcurrentRequestCounter _counter;

    public ConcurrencyLabController(ConcurrentRequestCounter counter) => _counter = counter;

    [HttpPost("counter/increment")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public ActionResult<int> IncrementCounter()
        => Ok(_counter.Increment());

    [HttpGet("counter")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public ActionResult<int> GetCounter()
        => Ok(_counter.Current);

    [HttpPost("counter/reset")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public ActionResult<int> ResetCounter()
        => Ok(_counter.Reset());
}
