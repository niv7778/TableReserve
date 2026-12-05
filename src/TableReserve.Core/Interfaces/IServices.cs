using TableReserve.Core.Entities;
using TableReserve.Core.Models;

namespace TableReserve.Core.Interfaces;

public interface IAuthService
{
    Task<AppUser> RegisterDinerAsync(string email, string fullName, string password);
    Task<AppUser?> ValidateAsync(string email, string password);
}

public interface IRestaurantService
{
    Task<IReadOnlyList<Restaurant>> SearchAsync(string? query, string? cuisine);
    Task<IReadOnlyList<string>> GetCuisinesAsync();
    Task<Restaurant?> GetAsync(int id);
    Task<IReadOnlyList<DiningTable>> GetTablesAsync(int restaurantId);
    Task AddTableAsync(int restaurantId, string label, int capacity, UserContext actor);
    Task SetTableActiveAsync(int tableId, bool active, UserContext actor);
}

public interface IReservationService
{
    /// <summary>Raised after a reservation is saved as Confirmed (M2 turns this into a Service Bus message).</summary>
    event EventHandler<ReservationConfirmedEventArgs>? ReservationConfirmed;

    Task<IReadOnlyList<SlotAvailability>> GetAvailabilityAsync(int restaurantId, DateOnly date, int partySize);
    Task<Reservation> CreateAsync(CreateReservationCommand command);
    Task CancelAsync(int reservationId, UserContext actor);
    Task<IReadOnlyList<Reservation>> GetForUserAsync(int userId);
    Task<ReservationDetails> GetDetailsAsync(int reservationId, UserContext actor);
    Task SavePreOrderAsync(int reservationId, UserContext actor, IReadOnlyDictionary<int, int> quantities);
}

public interface IMenuService
{
    /// <summary>Menu of one restaurant. An item must carry ALL of the selected tags.</summary>
    Task<IReadOnlyList<MenuItem>> GetMenuAsync(int restaurantId, IReadOnlyCollection<int>? tagIds = null, string? search = null, bool onlyAvailable = true);
    Task<IReadOnlyList<DietaryTag>> GetTagsAsync();
    Task<MenuItem?> GetItemAsync(int id);
    Task<MenuItem> SaveItemAsync(MenuItemInput input, UserContext actor);
    Task DeleteItemAsync(int id, UserContext actor);
}

public interface IReportService
{
    Task<IReadOnlyList<PeakHourRow>> GetPeakHoursAsync(UserContext actor, DateOnly from, DateOnly to, int? restaurantId);
    Task<IReadOnlyList<ReservationSummary>> GetSummariesAsync(UserContext actor, int? restaurantId);
}

public interface ICsvExportService
{
    byte[] Export<T>(IEnumerable<T> rows, IReadOnlyList<CsvColumn<T>> columns);
    byte[] ExportPeakHours(IEnumerable<PeakHourRow> rows);
}
