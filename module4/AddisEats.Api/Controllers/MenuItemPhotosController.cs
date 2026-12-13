using AddisEats.Api.Authorization;
using AddisEats.Api.Errors;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Menu Photos")]
[Route("api/v1/menu-items")]
[Authorize]
public sealed class MenuItemPhotosController : ApiControllerBase
{
    private readonly IRestaurantMenuService _menu;
    private readonly IRestaurantService _restaurants;
    private readonly IAuthorizationService _authorization;
    private readonly IPhotoService _photos;

    public MenuItemPhotosController(
        IRestaurantMenuService menu,
        IRestaurantService restaurants,
        IAuthorizationService authorization,
        IPhotoService photos)
    {
        _menu = menu;
        _restaurants = restaurants;
        _authorization = authorization;
        _photos = photos;
    }

    /// <summary>Returns the public photo for a menu item.</summary>
    [HttpGet("{id:int}/photo", Name = "GetMenuItemPhoto")]
    [AllowAnonymous]
    [Produces("image/jpeg", "image/png", "image/webp")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetPhoto(int id, CancellationToken cancellationToken)
    {
        var item = _menu.Find(id);
        if (item is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound,
                "Menu item not found.", $"Menu item {id} does not exist.");

        if (item.Photo is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuPhotoNotFound,
                "Menu photo not found.", "This menu item has no photo.");

        var stream = await _photos.OpenAsync(item.Photo, cancellationToken);
        if (stream is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuPhotoNotFound,
                "Menu photo not found.", "This menu item has no photo.");

        Response.Headers.CacheControl = "public, max-age=604800";
        return File(stream, item.Photo.ContentType);
    }

    /// <summary>Uploads or replaces a menu photo owned by the verified restaurant.</summary>
    [HttpPost("{id:int}/photo")]
    [Authorize(Policy = "VerifiedRestaurant")]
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
        var item = _menu.Find(id);
        if (item is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound,
                "Menu item not found.", $"Menu item {id} does not exist.");

        var restaurant = _restaurants.GetById(item.RestaurantId);
        if (!restaurant.IsSuccess)
            return Fail(restaurant.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User, restaurant.Value, OrderOperations.ManageMenu);
        if (!authorization.Succeeded)
            return Forbid();

        await using var input = file.OpenReadStream();
        var saved = await _photos.SaveAsync(
            input, file.Length, file.FileName, file.ContentType, cancellationToken);
        if (!saved.IsSuccess)
            return Fail(saved.Error!);

        if (!_menu.SetPhoto(id, saved.Value!, out var previous))
        {
            await _photos.DeleteAsync(saved.Value!, cancellationToken);
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound,
                "Menu item not found.", $"Menu item {id} does not exist.");
        }

        if (previous is not null)
            await _photos.DeleteAsync(previous, cancellationToken);

        var response = new PhotoUploadResponse(id, saved.Value!.OriginalName);
        return CreatedAtRoute("GetMenuItemPhoto", new { id }, response);
    }
}
