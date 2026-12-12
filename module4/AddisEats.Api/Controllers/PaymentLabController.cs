using AddisEats.Api.Errors;
using AddisEats.Api.Services;
using AddisEats.Api.Validation;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/lab/payment")]
public class PaymentLabController : ApiControllerBase
{
    private readonly IPaymentProvider _provider;

    public PaymentLabController(IPaymentProvider provider) => _provider = provider;

    public class ChargeRequest
    {
        [EtbAmount]
        public decimal AmountEtb { get; set; }
    }

    [HttpPost]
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
