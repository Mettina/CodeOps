using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public interface IRestaurantMenuService
{
    IReadOnlyList<RestaurantMenuItem> ForRestaurant(int restaurantId, string? category);
    IReadOnlyList<RestaurantMenuItem> All(string? category);
    RestaurantMenuItem? Find(int id);
    RestaurantMenuItem Add(int restaurantId, string name, string category, decimal priceEtb);
    bool Update(int id, string name, string category, decimal priceEtb);
    bool Remove(int id);
    bool SetPhoto(int id, PhotoMetadata photo, out PhotoMetadata? previous);
}