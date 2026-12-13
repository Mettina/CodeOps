using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Orders")]
[Route("api/v1/orders")]
[Authorize]
public class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders) => _orders = orders;

    // GET /api/v1/orders/91
    /// <summary>Gets one order by its id.</summary>
    /// <response code="200">The order.</response>
    /// <response code="404">ORDER_NOT_FOUND.</response>
    /// <response code="500">INTERNAL_ERROR.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> GetOne(int id)
    {
        var result = _orders.GetById(id);
        if (!result.IsSuccess)
        {
            return Fail(result.Error!);
        }

        return result.Value!.ToDto();
    }

    // POST /api/v1/orders
    // The request carries no prices or totals: they are computed on the server from the menu.
    /// <summary>Places a new order for delivery. Prices and totals are computed on the server.</summary>
    /// <response code="201">The order was placed.</response>
    /// <response code="400">VALIDATION_FAILED: a field is missing or invalid.</response>
    /// <response code="404">RESTAURANT_NOT_FOUND.</response>
    /// <response code="409">RESTAURANT_CLOSED: the restaurant is not open now.</response>
    /// <response code="415">The body is not JSON.</response>
    /// <response code="422">MENU_ITEM_NOT_IN_RESTAURANT or AMOUNT_INVALID (below 100 ETB).</response>
    /// <response code="500">INTERNAL_ERROR.</response>
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> Create([FromBody] CreateOrderRequest req)
    {
        var result = _orders.Place(req);
        if (!result.IsSuccess)
        {
            return Fail(result.Error!);
        }

        Order order = result.Value!;
        return CreatedAtAction(nameof(GetOne), new { id = order.Id }, order.ToDto());
    }

    // PATCH /api/v1/orders/91/status   body: { "status": "Preparing" }
    /// <summary>Changes the status of an order.</summary>
    /// <response code="200">The updated order.</response>
    /// <response code="400">VALIDATION_FAILED: missing or unknown status.</response>
    /// <response code="404">ORDER_NOT_FOUND.</response>
    /// <response code="409">ORDER_ALREADY_FINALIZED: it is delivered or cancelled.</response>
    /// <response code="415">The body is not JSON.</response>
    /// <response code="500">INTERNAL_ERROR.</response>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<OrderDto> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest req)
    {
        // [Required] already guaranteed a value; a number outside the enum (e.g. 99) still gets through binding.
        OrderStatus status = req.Status!.Value;
        if (!Enum.IsDefined(status))
        {
            ModelState.AddModelError(nameof(req.Status), "Unknown order status.");
            return FailValidation();
        }

        var result = _orders.UpdateStatus(id, status);
        if (!result.IsSuccess)
        {
            return Fail(result.Error!);
        }

        return result.Value!.ToDto();
    }
}
