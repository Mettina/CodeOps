using AddisEats.Api.Authorization;
using AddisEats.Api.Errors;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Order Photos")]
[Route("api/v1/orders")]
[Authorize]
public sealed class OrderConfirmationPhotosController : ApiControllerBase
{
    private readonly IOrderService _orders;
    private readonly IAuthorizationService _authorization;
    private readonly IPhotoService _photos;

    public OrderConfirmationPhotosController(
        IOrderService orders,
        IAuthorizationService authorization,
        IPhotoService photos)
    {
        _orders = orders;
        _authorization = authorization;
        _photos = photos;
    }

    /// <summary>Returns a confirmation photo to a caller allowed to read the order.</summary>
    [HttpGet("{id:int}/confirmation-photo", Name = "GetOrderConfirmationPhoto")]
    [Produces("image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        var orderResult = _orders.GetById(id);
        if (!orderResult.IsSuccess)
            return Fail(orderResult.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User, orderResult.Value, OrderOperations.Read);
        if (!authorization.Succeeded)
            return Forbid();

        var photo = orderResult.Value!.ConfirmationPhoto;
        if (photo is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.OrderConfirmationNotFound,
                "Confirmation photo not found.", "This order has no confirmation photo.");

        var stream = await _photos.OpenAsync(photo, cancellationToken);
        if (stream is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.OrderConfirmationNotFound,
                "Confirmation photo not found.", "This order has no confirmation photo.");

        Response.Headers.CacheControl = "private, no-store";
        return File(stream, photo.ContentType);
    }

    /// <summary>Uploads or replaces a delivery confirmation for an order assigned to the courier.</summary>
    [HttpPost("{id:int}/confirmation-photo")]
    [Authorize(Roles = "Courier")]
    [EnableRateLimiting("orders")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(PhotoService.MaxFileBytes)]
    [ProducesResponseType(typeof(PhotoUploadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PhotoUploadResponse>> Upload(
        int id,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var orderResult = _orders.GetById(id);
        if (!orderResult.IsSuccess)
            return Fail(orderResult.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User, orderResult.Value, OrderOperations.Read);
        if (!authorization.Succeeded)
            return Forbid();

        await using var input = file.OpenReadStream();
        var saved = await _photos.SaveAsync(
            input, file.Length, file.FileName, file.ContentType, cancellationToken);
        if (!saved.IsSuccess)
            return Fail(saved.Error!);

        if (!_orders.SetConfirmationPhoto(id, saved.Value!, out var previous))
        {
            await _photos.DeleteAsync(saved.Value!, cancellationToken);
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.OrderNotFound,
                "Order not found.", $"Order {id} does not exist.");
        }

        if (previous is not null)
            await _photos.DeleteAsync(previous, cancellationToken);

        var response = new PhotoUploadResponse(id, saved.Value!.OriginalName);
        return CreatedAtRoute("GetOrderConfirmationPhoto", new { id }, response);
    }
}
