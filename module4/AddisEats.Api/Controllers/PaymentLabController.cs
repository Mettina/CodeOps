using AddisEats.Api.Errors;
using AddisEats.Api.Services;
using AddisEats.Api.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Lab")]
[Route("api/v1/lab/payment")]
[Authorize]
public class PaymentLabController : ApiControllerBase
{
    private readonly IPaymentProvider _provider;

    public PaymentLabController(IPaymentProvider provider) => _provider = provider;

    public class ChargeRequest
    {
        /// <summary>Amount in ETB.</summary>
        /// <example>480.50</example>
        [EtbAmount]
        public decimal AmountEtb { get; set; }
    }

    /// <summary>Lab: charges an amount with the configured provider.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PaymentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status402PaymentRequired)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public IActionResult Charge(ChargeRequest request)
    {
        PaymentResult result = _provider.Charge(request.AmountEtb);

        // A refused charge is an exception: the exception middleware maps it to 402.
        if (!result.Success)
        {
            throw new PaymentDeclinedException(result.Provider);
        }

        return Ok(result);
    }
}
