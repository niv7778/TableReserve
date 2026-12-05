using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;

namespace TableReserve.Core.Services;

public class ReservationService : IReservationService
{
    public const int MaxPartySize = 20;
    public const int MaxQuantityPerDish = 20;

    private readonly IRepository<Reservation> _reservations;
    private readonly IRepository<DiningTable> _tables;
    private readonly IRepository<TimeSlot> _slots;
    private readonly IRepository<MenuItem> _menuItems;
    private readonly IRepository<PreOrder> _preOrders;
    private readonly TimeProvider _clock;

    public ReservationService(
        IRepository<Reservation> reservations,
        IRepository<DiningTable> tables,
        IRepository<TimeSlot> slots,
        IRepository<MenuItem> menuItems,
        IRepository<PreOrder> preOrders,
        TimeProvider clock)
    {
        _reservations = reservations;
        _tables = tables;
        _slots = slots;
        _menuItems = menuItems;
        _preOrders = preOrders;
        _clock = clock;
    }

    public event EventHandler<ReservationConfirmedEventArgs>? ReservationConfirmed;

    private DateTime Now() => _clock.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<SlotAvailability>> GetAvailabilityAsync(int restaurantId, DateOnly date, int partySize)
    {
        EnsurePartySize(partySize);

        var slots = await _slots.ListAsync(s => s.RestaurantId == restaurantId);
        var tables = await _tables.ListAsync(t => t.RestaurantId == restaurantId && t.IsActive && t.Capacity >= partySize);
        var taken = await _reservations.ListAsync(r =>
            r.RestaurantId == restaurantId && r.Date == date && r.Status != ReservationStatus.Cancelled);
        var now = Now();

        return slots
            .OrderBy(s => s.StartTime)
            .Select(slot =>
            {
                var isPast = date.ToDateTime(slot.StartTime) <= now;
                IReadOnlyList<DiningTable> free = isPast
                    ? new List<DiningTable>()
                    : tables
                        .Where(t => !taken.Any(b => b.TimeSlotId == slot.Id && b.DiningTableId == t.Id))
                        .OrderBy(t => t.Capacity)   // best fit first
                        .ThenBy(t => t.Label)
                        .ToList();
                return new SlotAvailability(slot, free);
            })
            .ToList();
    }

    public async Task<Reservation> CreateAsync(CreateReservationCommand cmd)
    {
        EnsurePartySize(cmd.PartySize);

        var slot = await _slots.GetByIdAsync(cmd.TimeSlotId)
                   ?? throw new BookingException("That time slot does not exist.");
        if (slot.RestaurantId != cmd.RestaurantId)
            throw new BookingException("That time slot does not belong to this restaurant.");
        if (cmd.Date.ToDateTime(slot.StartTime) <= Now())
            throw new BookingException("That time slot has already started. Please pick a later one.");

        var table = await _tables.GetByIdAsync(cmd.DiningTableId)
                    ?? throw new BookingException("That table does not exist.");
        if (table.RestaurantId != cmd.RestaurantId || !table.IsActive)
            throw new BookingException("That table is not available at this restaurant.");
        if (cmd.PartySize > table.Capacity)
            throw new BookingException($"Table {table.Label} seats {table.Capacity}; your party is {cmd.PartySize}.");

        var clash = await _reservations.ListAsync(r =>
            r.DiningTableId == table.Id && r.TimeSlotId == slot.Id && r.Date == cmd.Date &&
            r.Status != ReservationStatus.Cancelled);
        if (clash.Count > 0)
            throw new BookingException("That table is already booked for the selected slot.");

        var reservation = new Reservation
        {
            RestaurantId = cmd.RestaurantId,
            DiningTableId = table.Id,
            TimeSlotId = slot.Id,
            AppUserId = cmd.AppUserId,
            Date = cmd.Date,
            PartySize = cmd.PartySize,
            Notes = string.IsNullOrWhiteSpace(cmd.Notes) ? null : cmd.Notes.Trim(),
            Status = ReservationStatus.Confirmed,
            CreatedAt = _clock.GetUtcNow().UtcDateTime
        };

        await _reservations.AddAsync(reservation);
        await _reservations.SaveChangesAsync();

        ReservationConfirmed?.Invoke(this, new ReservationConfirmedEventArgs(reservation));
        return reservation;
    }

    public async Task CancelAsync(int reservationId, UserContext actor)
    {
        var reservation = await _reservations.GetByIdAsync(reservationId)
                          ?? throw new BookingException("Reservation not found.");
        if (!CanAccess(reservation, actor))
            throw new UnauthorizedAccessException("You cannot cancel this reservation.");
        if (reservation.Status == ReservationStatus.Cancelled) return;

        reservation.Status = ReservationStatus.Cancelled;
        _reservations.Update(reservation);
        await _reservations.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<Reservation>> GetForUserAsync(int userId)
    {
        var list = await _reservations.ListAsync(
            r => r.AppUserId == userId, r => r.Restaurant, r => r.TimeSlot, r => r.DiningTable);
        return list.OrderByDescending(r => r.Date).ThenBy(r => r.TimeSlot.StartTime).ToList();
    }

    public async Task<ReservationDetails> GetDetailsAsync(int reservationId, UserContext actor)
    {
        var reservation = await _reservations.GetByIdAsync(
                              reservationId, r => r.Restaurant, r => r.DiningTable, r => r.TimeSlot)
                          ?? throw new BookingException("Reservation not found.");
        if (!CanAccess(reservation, actor))
            throw new UnauthorizedAccessException("You cannot view this reservation.");

        var lines = await _preOrders.ListAsync(p => p.ReservationId == reservationId, p => p.MenuItem);
        return new ReservationDetails(reservation, lines.OrderBy(l => l.MenuItem?.Name).ToList());
    }

    public async Task SavePreOrderAsync(int reservationId, UserContext actor, IReadOnlyDictionary<int, int> quantities)
    {
        var reservation = await _reservations.GetByIdAsync(reservationId)
                          ?? throw new BookingException("Reservation not found.");
        if (reservation.AppUserId != actor.UserId)
            throw new UnauthorizedAccessException("Only the diner who booked can change the pre-order.");
        if (reservation.Status == ReservationStatus.Cancelled)
            throw new BookingException("This reservation was cancelled.");

        var slot = await _slots.GetByIdAsync(reservation.TimeSlotId)
                   ?? throw new BookingException("The reservation's time slot no longer exists.");
        if (reservation.Date.ToDateTime(slot.StartTime) <= Now())
            throw new BookingException("This reservation has already started; the pre-order is closed.");

        var wanted = quantities.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value);
        if (wanted.Values.Any(q => q > MaxQuantityPerDish))
            throw new BookingException($"You can order at most {MaxQuantityPerDish} of any dish.");

        var ids = wanted.Keys.ToArray();
        var items = ids.Length == 0
            ? new List<MenuItem>()
            : (await _menuItems.ListAsync(m => ids.Contains(m.Id))).ToList();

        if (items.Count != ids.Length) throw new BookingException("One or more dishes no longer exist.");
        if (items.Any(m => m.RestaurantId != reservation.RestaurantId))
            throw new BookingException("You can only pre-order dishes from the restaurant you booked.");
        if (items.Any(m => !m.IsAvailable))
            throw new BookingException("One or more dishes are currently unavailable.");

        // Update lines in place (avoids delete+insert clashing with the unique index).
        var existing = await _preOrders.ListAsync(p => p.ReservationId == reservationId);
        foreach (var line in existing)
        {
            if (wanted.TryGetValue(line.MenuItemId, out var qty))
            {
                line.Quantity = qty;
                line.UnitPrice = items.First(i => i.Id == line.MenuItemId).Price;
                _preOrders.Update(line);
            }
            else
            {
                _preOrders.Remove(line);
            }
        }

        foreach (var item in items.Where(i => existing.All(e => e.MenuItemId != i.Id)))
        {
            await _preOrders.AddAsync(new PreOrder
            {
                ReservationId = reservationId,
                MenuItemId = item.Id,
                Quantity = wanted[item.Id],
                UnitPrice = item.Price
            });
        }

        await _preOrders.SaveChangesAsync();
    }

    private static bool CanAccess(Reservation r, UserContext actor) =>
        r.AppUserId == actor.UserId || actor.CanManageRestaurant(r.RestaurantId);

    private static void EnsurePartySize(int partySize)
    {
        if (partySize < 1 || partySize > MaxPartySize)
            throw new BookingException($"Party size must be between 1 and {MaxPartySize}.");
    }
}
