using AddisEats.Api.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Lab")]
[Route("api/v1/lab/delivery-options")]
[Authorize]
public class DeliveryOptionsController : ControllerBase
{
    private readonly DeliveryOptions _options;

    public DeliveryOptionsController(IOptions<DeliveryOptions> options)
        => _options = options.Value;

    /// <summary>Lab: shows delivery fee settings.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Get() => Ok(new
    {
        freeAboveEtb = _options.FreeAboveEtb,
        defaultFeeEtb = _options.DefaultFeeEtb
    });
}