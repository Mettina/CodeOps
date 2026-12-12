using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Lab")]
[Route("api/v1/lab/receipt")]
public class ReceiptController : ControllerBase
{
    private readonly IReceiptFormatter _formatter;

    public ReceiptController(IReceiptFormatter formatter) => _formatter = formatter;

    /// <summary>Lab: formats a receipt total.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Get([FromQuery] decimal totalEtb)
        => Ok(new { receipt = _formatter.Format(totalEtb) });
}