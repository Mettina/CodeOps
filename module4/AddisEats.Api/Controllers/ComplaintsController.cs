using AddisEats.Api.Authorization;
using AddisEats.Api.Data;
using AddisEats.Api.Errors;
using AddisEats.Api.Events;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Orders")]
[Route("api/v1/orders/{orderId:int}/complaints")]
[Authorize(Roles = "Customer")]
public sealed class ComplaintsController : ApiControllerBase
{
    private readonly IOrderService _orders;
    private readonly IAuthorizationService _authorization;
    private readonly ComplaintStore _complaints;
    private readonly IOrderEventBus _events;

    public ComplaintsController(
        IOrderService orders,
        IAuthorizationService authorization,
        ComplaintStore complaints,
        IOrderEventBus events)
    {
        _orders = orders;
        _authorization = authorization;
        _complaints = complaints;
        _events = events;
    }

    /// <summary>Stores an order complaint and queues classification without waiting for the model.</summary>
    [HttpPost]
    [EnableRateLimiting("orders")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDto>> Create(
        int orderId,
        [FromBody] CreateComplaintRequest request)
    {
        var orderResult = _orders.GetById(orderId);
        if (!orderResult.IsSuccess)
            return Fail(orderResult.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User,
            orderResult.Value,
            OrderOperations.CreateComplaint);
        if (!authorization.Succeeded)
            return Forbid();

        var complaint = _complaints.Add(orderId, request.Text.Trim());
        var response = ComplaintDto.From(complaint);
        await _events.RaiseAsync(new ComplaintRaised(
            complaint.Id,
            orderId,
            HttpContext.TraceIdentifier));

        return CreatedAtAction(
            nameof(GetOne),
            new { orderId, complaintId = complaint.Id },
            response);
    }

    /// <summary>Gets complaint classification status without returning the submitted text.</summary>
    [HttpGet("{complaintId:int}", Name = nameof(GetOne))]
    [EnableRateLimiting("orders")]
    [ProducesResponseType(typeof(ComplaintDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComplaintDto>> GetOne(int orderId, int complaintId)
    {
        var orderResult = _orders.GetById(orderId);
        if (!orderResult.IsSuccess)
            return Fail(orderResult.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User,
            orderResult.Value,
            OrderOperations.CreateComplaint);
        if (!authorization.Succeeded)
            return Forbid();

        var complaint = _complaints.FindForOrder(orderId, complaintId);
        if (complaint is null)
        {
            return Fail(
                StatusCodes.Status404NotFound,
                ErrorCodes.ComplaintNotFound,
                "Complaint not found.",
                $"Complaint {complaintId} does not exist for order {orderId}.");
        }

        return ComplaintDto.From(complaint);
    }
}
