
using AddisEats.Api.Errors;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Options;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/menu")]
public class MenuController : ApiControllerBase
{
    private readonly IMenuService _menuService;
    private readonly MenuOptions _menuOptions;

    public MenuController(IMenuService menuService, IOptions<MenuOptions> menuOptions)
    {
        _menuService = menuService;
        _menuOptions = menuOptions.Value;
    }

    [HttpGet]
    public ActionResult<PagedResult<MenuItem>> GetAll(
        [FromQuery] string? category,
        [FromQuery] int page = 1)
    {
        if (page < 1)
        {
            ModelState.AddModelError("page", "Page must be at least 1.");
            return FailValidation();
        }

        var items = _menuService.GetAll(category, page, _menuOptions.DefaultPageSize);
        return new PagedResult<MenuItem>(items, page, _menuOptions.DefaultPageSize, _menuService.Count(category));
    }

    [HttpGet("{id:int}")]
    public ActionResult<MenuItem> GetById(int id)
    {
        MenuItem? item = _menuService.GetById(id);
        if (item is null)
        {
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.MenuItemNotFound,
                "Menu item not found.", $"Menu item {id} does not exist.");
        }

        return item;
    }

    [HttpPost]
    public ActionResult<MenuItem> Create(CreateMenuItemRequest request)
    {
        if (request.PriceEtb <= 0m)
        {
            return Fail(StatusCodes.Status422UnprocessableEntity, ErrorCodes.AmountInvalid,
                "Price is not valid.", "PriceEtb must be greater than zero.");
        }

        MenuItem item = _menuService.Create(request.Name, request.Category, request.PriceEtb);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }
}
