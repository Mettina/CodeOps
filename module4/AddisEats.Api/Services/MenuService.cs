using AddisEats.Api.Common;
using AddisEats.Api.Errors;
using AddisEats.Api.Models;

namespace AddisEats.Api.Services;

public sealed class MenuService : IMenuService
{
    private readonly MenuStore _store;

    public MenuService(MenuStore store) => _store = store;

    public IReadOnlyList<MenuItem> GetAll(string? category, int page, int pageSize)
        => _store.Snapshot()
                 .Where(i => string.IsNullOrWhiteSpace(category)
                             || i.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
                 .OrderBy(i => i.Id)
                 .Skip((page - 1) * pageSize)
                 .Take(pageSize)
                 .ToList();

    public int Count(string? category)
        => _store.Snapshot()
                 .Count(i => string.IsNullOrWhiteSpace(category)
                             || i.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

    public Result<MenuItem> GetById(int id)
    {
        MenuItem? item = _store.Snapshot().FirstOrDefault(i => i.Id == id);
        return item is null
            ? Result<MenuItem>.Fail(ErrorCodes.MenuItemNotFound,
                $"Menu item {id} does not exist.", StatusCodes.Status404NotFound)
            : Result<MenuItem>.Ok(item);
    }

    public void Delete(int id) => _store.Remove(id);

    public MenuItem Create(string name, string category, decimal priceEtb)
    {
        if (priceEtb <= 0m)
        {
            throw new ArgumentException("Price must be greater than zero.", nameof(priceEtb));
        }

        return _store.Add(name, category, priceEtb);
    }
}