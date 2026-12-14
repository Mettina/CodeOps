using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Tags("Restaurants")]
[Route("api/v1/restaurants")]
[AllowAnonymous]
public class RestaurantsController : ApiControllerBase
{
    private readonly IRestaurantService _restaurants;
    private readonly IRestaurantMenuService _menu;

    public RestaurantsController(IRestaurantService restaurants, IRestaurantMenuService menu)
    {
        _restaurants = restaurants;
        _menu = menu;
    }

    // GET /api/v1/restaurants?area=Bole&areas=Piassa&maxFeeEtb=80&page=1&limit=5
    /// <summary>Lists restaurants, filtered by area or delivery fee.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RestaurantDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<PagedResult<RestaurantDto>> GetAll([FromQuery] RestaurantQuery q)
    {
        var results = _restaurants.Search(q).Select(r => r.ToDto()).ToList();
        return new PagedResult<RestaurantDto>(results, q.Page, q.Limit, _restaurants.CountAll(q));
    }

    // GET /api/v1/restaurants/3
    /// <summary>Gets one restaurant.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RestaurantDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<RestaurantDto> GetOne(int id)
    {
        var result = _restaurants.GetById(id);
        if (!result.IsSuccess)
        {
            return Fail(result.Error!);
        }

        return result.Value!.ToDto();
    }

    // GET /api/v1/restaurants/3/menu?category=Main
    /// <summary>Gets the menu of one restaurant.</summary>
    [HttpGet("{id:int}/menu")]
    [ProducesResponseType(typeof(PagedResult<MenuItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public ActionResult<PagedResult<MenuItemDto>> GetMenu(int id, [FromQuery] string? category)
    {
        var restaurant = _restaurants.GetById(id);
        if (!restaurant.IsSuccess)
        {
            return Fail(restaurant.Error!);
        }

        var items = _menu.ForRestaurant(id, category).Select(m => m.ToDto()).ToList();
        return new PagedResult<MenuItemDto>(items, 1, items.Count, items.Count);
    }
}
