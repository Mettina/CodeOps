using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
public class OrdersController : ApiControllerBase
{
    private readonly IOrderService _orders;

    public OrdersController(IOrderService orders) => _orders = orders;

    // GET /api/v1/orders/91
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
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
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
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
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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
