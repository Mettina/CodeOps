using AddisEats.Api.Errors;
using AddisEats.Api.Models;
using AddisEats.Api.Models.Dtos;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

[ApiController]
[Route("api/v1/restaurants")]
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
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<PagedResult<RestaurantDto>> GetAll([FromQuery] RestaurantQuery q)
    {
        var results = _restaurants.Search(q).Select(r => r.ToDto()).ToList();
        return new PagedResult<RestaurantDto>(results, q.Page, q.Limit, _restaurants.CountAll(q));
    }

    // GET /api/v1/restaurants/3
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<RestaurantDto> GetOne(int id)
    {
        var found = _restaurants.GetById(id);
        if (found is null)
        {
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.RestaurantNotFound,
                "Restaurant not found.", $"Restaurant {id} does not exist.");
        }

        return found.ToDto();
    }

    // GET /api/v1/restaurants/3/menu?category=Main
    [HttpGet("{id:int}/menu")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<PagedResult<MenuItemDto>> GetMenu(int id, [FromQuery] string? category)
    {
        if (_restaurants.GetById(id) is null)
        {
            return Fail(StatusCodes.Status404NotFound, ErrorCodes.RestaurantNotFound,
                "Restaurant not found.", $"Restaurant {id} does not exist.");
        }

        var items = _menu.ForRestaurant(id, category).Select(m => m.ToDto()).ToList();
        return new PagedResult<MenuItemDto>(items, 1, items.Count, items.Count);
    }
}
