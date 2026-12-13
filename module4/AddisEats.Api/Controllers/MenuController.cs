using AddisEats.Api.Authorization;
using AddisEats.Api.Errors;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Options;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Menu")]
[Route("api/v1/menu")]
[Authorize]
public class MenuController : ApiControllerBase
{
    private readonly IRestaurantMenuService _menu;
    private readonly IRestaurantService _restaurants;
    private readonly IAuthorizationService _authorization;
    private readonly IPhotoService _photos;
    private readonly MenuOptions _menuOptions;

    public MenuController(
        IRestaurantMenuService menu,
        IRestaurantService restaurants,
        IAuthorizationService authorization,
        IPhotoService photos,
        Microsoft.Extensions.Options.IOptions<MenuOptions> menuOptions)
    {
        _menu = menu;
        _restaurants = restaurants;
        _authorization = authorization;
        _photos = photos;
        _menuOptions = menuOptions.Value;
    }

    /// <summary>Lists menu items, optionally by category.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<MenuItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<PagedResult<MenuItemDto>> GetAll(
        [FromQuery] string? category,
        [FromQuery] int page = 1)
    {
        if (page < 1)
        {
            ModelState.AddModelError("page", "Page must be at least 1.");
            return FailValidation();
        }

        var all = _menu.All(category);
        var items = all.Skip((page - 1) * _menuOptions.DefaultPageSize)
            .Take(_menuOptions.DefaultPageSize)
            .Select(item => item.ToDto())
            .ToList();
        return new PagedResult<MenuItemDto>(items, page, _menuOptions.DefaultPageSize, all.Count);
    }

    /// <summary>Gets one menu item.</summary>
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<MenuItemDto> GetById(int id)
    {
        var item = _menu.Find(id);
        return item is null
            ? Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound, "Menu item not found.",
                $"Menu item {id} does not exist.")
            : item.ToDto();
    }

    /// <summary>Adds a menu item to a restaurant owned by the verified restaurant account.</summary>
    [HttpPost]
    [Authorize(Policy = "VerifiedRestaurant")]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MenuItemDto>> Create(CreateMenuItemRequest request)
    {
        var restaurant = _restaurants.GetById(request.RestaurantId);
        if (!restaurant.IsSuccess)
            return Fail(restaurant.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User, restaurant.Value, OrderOperations.ManageMenu);
        if (!authorization.Succeeded)
            return Forbid();

        var item = _menu.Add(request.RestaurantId, request.Name, request.Category, request.PriceEtb);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item.ToDto());
    }

    /// <summary>Updates a menu item belonging to the verified restaurant account.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "VerifiedRestaurant")]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<MenuItemDto>> Update(int id, UpdateMenuItemRequest request)
    {
        var item = _menu.Find(id);
        if (item is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound, "Menu item not found.",
                $"Menu item {id} does not exist.");

        var restaurant = _restaurants.GetById(item.RestaurantId);
        if (!restaurant.IsSuccess)
            return Fail(restaurant.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User, restaurant.Value, OrderOperations.ManageMenu);
        if (!authorization.Succeeded)
            return Forbid();

        if (!_menu.Update(id, request.Name, request.Category, request.PriceEtb))
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound, "Menu item not found.",
                $"Menu item {id} does not exist.");

        return new MenuItemDto(id, request.Name, request.Category, request.PriceEtb);
    }

    /// <summary>Removes a menu item from its owning restaurant.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "VerifiedRestaurant")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var item = _menu.Find(id);
        if (item is null)
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound, "Menu item not found.",
                $"Menu item {id} does not exist.");

        var restaurant = _restaurants.GetById(item.RestaurantId);
        if (!restaurant.IsSuccess)
            return Fail(restaurant.Error!);

        var authorization = await _authorization.AuthorizeAsync(
            User, restaurant.Value, OrderOperations.ManageMenu);
        if (!authorization.Succeeded)
            return Forbid();

        if (item.Photo is not null)
            await _photos.DeleteAsync(item.Photo, cancellationToken);

        _menu.Remove(id);
        return NoContent();
    }
}
