using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class RestaurantMenuService : IRestaurantMenuService
{
    private readonly InMemoryDb _db;

    public RestaurantMenuService(InMemoryDb db) => _db = db;

    public IReadOnlyList<RestaurantMenuItem> ForRestaurant(int restaurantId, string? category)
        => _db.MenuItems
              .Where(m => m.RestaurantId == restaurantId)
              .Where(m => string.IsNullOrWhiteSpace(category)
                          || m.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
              .OrderBy(m => m.Id)
              .ToList();

    public IReadOnlyList<RestaurantMenuItem> All(string? category)
        => _db.MenuItems
              .Where(m => string.IsNullOrWhiteSpace(category)
                          || m.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
              .OrderBy(m => m.Id)
              .ToList();

    public RestaurantMenuItem? Find(int id)
        => _db.MenuItems.SingleOrDefault(item => item.Id == id);

    public RestaurantMenuItem Add(int restaurantId, string name, string category, decimal priceEtb)
        => _db.AddMenuItem(restaurantId, name, category, priceEtb);

    public bool Update(int id, string name, string category, decimal priceEtb)
        => _db.UpdateMenuItem(id, name, category, priceEtb);

    public bool Remove(int id)
        => _db.RemoveMenuItem(id);

    public bool SetPhoto(int id, PhotoMetadata photo, out PhotoMetadata? previous)
        => _db.SetMenuItemPhoto(id, photo, out previous);
}