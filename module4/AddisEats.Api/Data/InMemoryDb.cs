using AddisEats.Api.Models;

namespace AddisEats.Api.Data;

public sealed class InMemoryDb
{
    private readonly object _menuGate = new();
    private readonly List<RestaurantMenuItem> _menuItems;
    private int _nextMenuItemId;

    public IReadOnlyList<Restaurant> Restaurants { get; }
    public IReadOnlyList<RestaurantMenuItem> MenuItems
    {
        get
        {
            lock (_menuGate)
                return _menuItems.ToArray();
        }
    }

    public InMemoryDb()
    {
        Restaurants = SeedData.Restaurants();
        _menuItems = SeedData.MenuItemsFor(Restaurants);
        _nextMenuItemId = _menuItems.Max(item => item.Id) + 1;
    }

    public RestaurantMenuItem AddMenuItem(int restaurantId, string name, string category, decimal priceEtb)
    {
        lock (_menuGate)
        {
            var item = new RestaurantMenuItem
            {
                Id = _nextMenuItemId++,
                RestaurantId = restaurantId,
                Name = name,
                Category = category,
                PriceEtb = priceEtb
            };
            _menuItems.Add(item);
            return item;
        }
    }

    public bool RemoveMenuItem(int id)
    {
        lock (_menuGate)
        {
            var item = _menuItems.SingleOrDefault(menuItem => menuItem.Id == id);
            return item is not null && _menuItems.Remove(item);
        }
    }

    public bool UpdateMenuItem(int id, string name, string category, decimal priceEtb)
    {
        lock (_menuGate)
        {
            var item = _menuItems.SingleOrDefault(menuItem => menuItem.Id == id);
            if (item is null)
                return false;

            item.Name = name;
            item.Category = category;
            item.PriceEtb = priceEtb;
            return true;
        }
    }

    public bool SetMenuItemPhoto(int id, PhotoMetadata photo, out PhotoMetadata? previous)
    {
        lock (_menuGate)
        {
            var item = _menuItems.SingleOrDefault(menuItem => menuItem.Id == id);
            if (item is null)
            {
                previous = null;
                return false;
            }

            previous = item.Photo;
            item.Photo = photo;
            return true;
        }
    }
}