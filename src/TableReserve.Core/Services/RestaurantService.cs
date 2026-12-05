using System.Linq.Expressions;
using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;

namespace TableReserve.Core.Services;

public class RestaurantService : IRestaurantService
{
    private readonly IRepository<Restaurant> _restaurants;
    private readonly IRepository<DiningTable> _tables;

    public RestaurantService(IRepository<Restaurant> restaurants, IRepository<DiningTable> tables)
    {
        _restaurants = restaurants;
        _tables = tables;
    }

    public async Task<IReadOnlyList<Restaurant>> SearchAsync(string? query, string? cuisine)
    {
        var q = query?.Trim();
        var c = cuisine?.Trim();

        Expression<Func<Restaurant, bool>> filter = r =>
            (string.IsNullOrEmpty(c) || r.Cuisine == c) &&
            (string.IsNullOrEmpty(q) || r.Name.Contains(q) || r.Cuisine.Contains(q) || r.Address.Contains(q));

        return (await _restaurants.ListAsync(filter)).OrderBy(r => r.Name).ToList();
    }

    public async Task<IReadOnlyList<string>> GetCuisinesAsync() =>
        (await _restaurants.ListAsync()).Select(r => r.Cuisine).Distinct().OrderBy(c => c).ToList();

    public Task<Restaurant?> GetAsync(int id) => _restaurants.GetByIdAsync(id);

    public async Task<IReadOnlyList<DiningTable>> GetTablesAsync(int restaurantId) =>
        (await _tables.ListAsync(t => t.RestaurantId == restaurantId))
        .OrderBy(t => t.Label, StringComparer.OrdinalIgnoreCase).ToList();

    public async Task AddTableAsync(int restaurantId, string label, int capacity, UserContext actor)
    {
        if (!actor.CanManageRestaurant(restaurantId))
            throw new UnauthorizedAccessException("You can only manage tables of your own restaurant.");
        if (string.IsNullOrWhiteSpace(label))
            throw new BookingException("A table needs a label.");
        if (capacity < 1 || capacity > ReservationService.MaxPartySize)
            throw new BookingException($"Capacity must be between 1 and {ReservationService.MaxPartySize}.");

        label = label.Trim();
        var same = await _tables.ListAsync(t => t.RestaurantId == restaurantId && t.Label == label);
        if (same.Count > 0) throw new BookingException($"Table {label} already exists.");

        await _tables.AddAsync(new DiningTable { RestaurantId = restaurantId, Label = label, Capacity = capacity });
        await _tables.SaveChangesAsync();
    }

    public async Task SetTableActiveAsync(int tableId, bool active, UserContext actor)
    {
        var table = await _tables.GetByIdAsync(tableId) ?? throw new BookingException("Table not found.");
        if (!actor.CanManageRestaurant(table.RestaurantId))
            throw new UnauthorizedAccessException("You can only manage tables of your own restaurant.");

        // Tables are deactivated, never deleted, so past reservations keep their table.
        table.IsActive = active;
        _tables.Update(table);
        await _tables.SaveChangesAsync();
    }
}
