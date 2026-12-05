namespace TableReserve.Core.Entities;

public enum ReservationStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2
}

public class Reservation : IEntity
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public int DiningTableId { get; set; }
    public DiningTable DiningTable { get; set; } = null!;
    public int TimeSlotId { get; set; }
    public TimeSlot TimeSlot { get; set; } = null!;
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;

    public DateOnly Date { get; set; }
    public int PartySize { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Confirmed;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<PreOrder> PreOrders { get; set; } = new List<PreOrder>();
}

/// <summary>One dish line (item x quantity) ordered ahead of a reservation.</summary>
public class PreOrder : IEntity
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public int MenuItemId { get; set; }
    public MenuItem MenuItem { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

/// <summary>Written by the SQL trigger trg_Reservation_StatusAudit whenever a status changes.</summary>
public class ReservationAudit : IEntity
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public int? OldStatus { get; set; }
    public int NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
}
