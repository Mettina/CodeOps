using AddisEats.Api.Common;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IRestaurantService
{
    IReadOnlyList<Restaurant> Search(RestaurantQuery q);
    Result<Restaurant> GetById(int id);
    int CountAll(RestaurantQuery q);
}
