using System.Linq.Expressions;
using TableReserve.Core.Entities;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;
using TableReserve.Core.Services;

namespace TableReserve.Tests;

/// <summary>List-backed repository: lets service tests run with no database.</summary>
public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    public List<T> Items { get; } = new();

    public Task<T?> GetByIdAsync(int id, params Expression<Func<T, object>>[] includes) =>
        Task.FromResult(Items.FirstOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>>? filter = null, params Expression<Func<T, object>>[] includes)
    {
        var predicate = filter?.Compile();
        IReadOnlyList<T> result = Items.Where(e => predicate is null || predicate(e)).ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(T entity)
    {
        if (entity.Id == 0) entity.Id = Items.Count == 0 ? 1 : Items.Max(e => e.Id) + 1;
        Items.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(T entity) { }
    public void Remove(T entity) => Items.Remove(entity);
    public Task SaveChangesAsync() => Task.CompletedTask;
}

public class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;
    public FixedTimeProvider(DateTimeOffset now) => _now = now;
    public override DateTimeOffset GetUtcNow() => _now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public class FakeReportRepository : IReportRepository
{
    public int? LastRestaurantId { get; private set; } = -1;

    public Task<IReadOnlyList<PeakHourRow>> GetPeakHoursAsync(int? restaurantId, DateOnly from, DateOnly to)
    {
        LastRestaurantId = restaurantId;
        return Task.FromResult<IReadOnlyList<PeakHourRow>>(new List<PeakHourRow>());
    }

    public Task<IReadOnlyList<ReservationSummary>> GetSummariesAsync(int? restaurantId, int take)
    {
        LastRestaurantId = restaurantId;
        return Task.FromResult<IReadOnlyList<ReservationSummary>>(new List<ReservationSummary>());
    }
}

/// <summary>
/// A tiny world: "now" is 10:00 on 2030-06-10. Restaurant 1 has tables T1 (2 seats), T2 (4), T3 (8)
/// and slots 09:00 (already past today), 18:00 and 20:00.
/// </summary>
public class Fixture
{
    public static readonly DateTimeOffset Now = new(2030, 6, 10, 10, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = new(2030, 6, 10);
    public static readonly DateOnly Tomorrow = new(2030, 6, 11);

    public InMemoryRepository<Reservation> Reservations { get; } = new();
    public InMemoryRepository<DiningTable> Tables { get; } = new();
    public InMemoryRepository<TimeSlot> Slots { get; } = new();
    public InMemoryRepository<MenuItem> MenuItems { get; } = new();
    public InMemoryRepository<PreOrder> PreOrders { get; } = new();
    public ReservationService Service { get; }

    public Fixture()
    {
        Tables.Items.AddRange(new[]
        {
            new DiningTable { Id = 1, RestaurantId = 1, Label = "T1", Capacity = 2 },
            new DiningTable { Id = 2, RestaurantId = 1, Label = "T2", Capacity = 4 },
            new DiningTable { Id = 3, RestaurantId = 1, Label = "T3", Capacity = 8 },
            new DiningTable { Id = 4, RestaurantId = 2, Label = "X1", Capacity = 4 }
        });
        Slots.Items.AddRange(new[]
        {
            new TimeSlot { Id = 1, RestaurantId = 1, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(10, 30) },
            new TimeSlot { Id = 2, RestaurantId = 1, StartTime = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 30) },
            new TimeSlot { Id = 3, RestaurantId = 1, StartTime = new TimeOnly(20, 0), EndTime = new TimeOnly(21, 30) },
            new TimeSlot { Id = 4, RestaurantId = 2, StartTime = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 30) }
        });
        MenuItems.Items.AddRange(new[]
        {
            new MenuItem { Id = 1, RestaurantId = 1, Name = "Soup", Price = 5m },
            new MenuItem { Id = 2, RestaurantId = 1, Name = "Steak", Price = 20m },
            new MenuItem { Id = 3, RestaurantId = 2, Name = "Other place dish", Price = 9m }
        });

        Service = new ReservationService(Reservations, Tables, Slots, MenuItems, PreOrders, new FixedTimeProvider(Now));
    }

    public Reservation AddReservation(int tableId, int slotId, DateOnly date,
        ReservationStatus status = ReservationStatus.Confirmed, int userId = 10, int restaurantId = 1)
    {
        var r = new Reservation
        {
            Id = Reservations.Items.Count + 1,
            RestaurantId = restaurantId, DiningTableId = tableId, TimeSlotId = slotId,
            AppUserId = userId, Date = date, PartySize = 2, Status = status
        };
        Reservations.Items.Add(r);
        return r;
    }

    public static CreateReservationCommand Command(
        int tableId = 2, int slotId = 2, int partySize = 3, int restaurantId = 1, DateOnly? date = null) =>
        new(restaurantId, tableId, slotId, date ?? Tomorrow, partySize, 10, null);
}
