using TableReserve.Core.Entities;

namespace TableReserve.Core.Models;

/// <summary>Who is calling a service: passed in explicitly so services stay web-agnostic.</summary>
public record UserContext(int UserId, string Role, int? RestaurantId)
{
    public bool IsAdmin => Role == Roles.Admin;
    public bool IsStaff => Role == Roles.Admin || Role == Roles.Manager;

    public bool CanManageRestaurant(int restaurantId) =>
        IsAdmin || (Role == Roles.Manager && RestaurantId == restaurantId);
}

public record CreateReservationCommand(
    int RestaurantId, int DiningTableId, int TimeSlotId, DateOnly Date,
    int PartySize, int AppUserId, string? Notes);

public record SlotAvailability(TimeSlot Slot, IReadOnlyList<DiningTable> Tables)
{
    public bool IsAvailable => Tables.Count > 0;
}

public record ReservationDetails(Reservation Reservation, IReadOnlyList<PreOrder> PreOrders)
{
    public decimal PreOrderTotal => PreOrders.Sum(p => p.Quantity * p.UnitPrice);
}

public record MenuItemInput(
    int? Id, int RestaurantId, string Name, string? Description,
    decimal Price, bool IsAvailable, IReadOnlyCollection<int> TagIds);

public class ReservationConfirmedEventArgs : EventArgs
{
    public ReservationConfirmedEventArgs(Reservation reservation) => Reservation = reservation;
    public Reservation Reservation { get; }
}

/// <summary>Row returned by the stored procedure usp_PeakHourReport.</summary>
public class PeakHourRow
{
    public TimeOnly SlotStart { get; set; }
    public int Reservations { get; set; }
    public int Covers { get; set; }
}

/// <summary>Row of the SQL view vw_ReservationSummary.</summary>
public class ReservationSummary
{
    public int ReservationId { get; set; }
    public int RestaurantId { get; set; }
    public string RestaurantName { get; set; } = "";
    public string TableLabel { get; set; } = "";
    public TimeOnly StartTime { get; set; }
    public DateOnly Date { get; set; }
    public int PartySize { get; set; }
    public ReservationStatus Status { get; set; }
    public string DinerName { get; set; } = "";
    public decimal PreOrderTotal { get; set; }
}

/// <summary>One column of a generic CSV export: a header and how to read the cell.</summary>
public record CsvColumn<T>(string Header, Func<T, string> Value);
