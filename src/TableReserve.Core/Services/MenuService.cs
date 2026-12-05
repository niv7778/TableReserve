using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;

namespace TableReserve.Core.Services;

public class MenuService : IMenuService
{
    private readonly IRepository<MenuItem> _items;
    private readonly IRepository<DietaryTag> _tags;
    private readonly IRepository<PreOrder> _preOrders;

    public MenuService(IRepository<MenuItem> items, IRepository<DietaryTag> tags, IRepository<PreOrder> preOrders)
    {
        _items = items;
        _tags = tags;
        _preOrders = preOrders;
    }

    public async Task<IReadOnlyList<MenuItem>> GetMenuAsync(
        int restaurantId, IReadOnlyCollection<int>? tagIds = null, string? search = null, bool onlyAvailable = true)
    {
        var items = await _items.ListAsync(
            m => m.RestaurantId == restaurantId && (!onlyAvailable || m.IsAvailable), m => m.Tags);

        IEnumerable<MenuItem> query = items;

        if (tagIds is { Count: > 0 })
            query = query.Where(m => tagIds.All(id => m.Tags.Any(t => t.Id == id)));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m =>
                m.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (m.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        return query.OrderBy(m => m.Name).ToList();
    }

    public async Task<IReadOnlyList<DietaryTag>> GetTagsAsync() =>
        (await _tags.ListAsync()).OrderBy(t => t.Name).ToList();

    public Task<MenuItem?> GetItemAsync(int id) => _items.GetByIdAsync(id, m => m.Tags);

    public async Task<MenuItem> SaveItemAsync(MenuItemInput input, UserContext actor)
    {
        if (!actor.CanManageRestaurant(input.RestaurantId))
            throw new UnauthorizedAccessException("You can only edit the menu of your own restaurant.");
        if (string.IsNullOrWhiteSpace(input.Name))
            throw new BookingException("A dish needs a name.");
        if (input.Price <= 0)
            throw new BookingException("Price must be greater than zero.");

        var tagIds = input.TagIds.Distinct().ToArray();
        var tags = tagIds.Length == 0
            ? new List<DietaryTag>()
            : (await _tags.ListAsync(t => tagIds.Contains(t.Id))).ToList();

        MenuItem item;
        if (input.Id is int id)
        {
            item = await _items.GetByIdAsync(id, m => m.Tags)
                   ?? throw new BookingException("Dish not found.");
            if (item.RestaurantId != input.RestaurantId)
                throw new UnauthorizedAccessException("That dish belongs to another restaurant.");
        }
        else
        {
            item = new MenuItem { RestaurantId = input.RestaurantId };
            await _items.AddAsync(item);
        }

        item.Name = input.Name.Trim();
        item.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        item.Price = input.Price;
        item.IsAvailable = input.IsAvailable;

        item.Tags.Clear();
        foreach (var tag in tags) item.Tags.Add(tag);

        _items.Update(item);
        await _items.SaveChangesAsync();
        return item;
    }

    public async Task DeleteItemAsync(int id, UserContext actor)
    {
        var item = await _items.GetByIdAsync(id) ?? throw new BookingException("Dish not found.");
        if (!actor.CanManageRestaurant(item.RestaurantId))
            throw new UnauthorizedAccessException("You can only edit the menu of your own restaurant.");

        // A dish that was ever pre-ordered is kept (history) and just hidden.
        var used = await _preOrders.ListAsync(p => p.MenuItemId == id);
        if (used.Count > 0)
        {
            item.IsAvailable = false;
            _items.Update(item);
        }
        else
        {
            _items.Remove(item);
        }

        await _items.SaveChangesAsync();
    }
}
