using AddisEats.Api.Errors;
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
        Order? order = _orders.GetById(id);
        if (order is null)
        {
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.OrderNotFound,
                "Order not found.", $"Order {id} does not exist.");
        }

        return order.ToDto();
    }

    // POST /api/v1/orders
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<OrderDto> Create([FromBody] CreateOrderRequest req)
    {
        Order order = _orders.Place(req);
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
        if (req.Status is null || !Enum.IsDefined(req.Status.Value))
        {
            ModelState.AddModelError("status", "A valid order status is required.");
            return FailValidation();
        }

        var (outcome, order) = _orders.UpdateStatus(id, req.Status.Value);

        return outcome switch
        {
            StatusChangeOutcome.NotFound => Fail(StatusCodes.Status404NotFound,
                ErrorCodes.OrderNotFound, "Order not found.", $"Order {id} does not exist."),
            StatusChangeOutcome.Conflict => Fail(StatusCodes.Status409Conflict,
                ErrorCodes.OrderAlreadyFinalized, "Order can no longer be changed.",
                $"Order {id} is already {order!.Status}."),
            _ => order!.ToDto()
        };
    }
}
