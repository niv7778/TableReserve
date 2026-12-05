namespace TableReserve.Core.Entities;

/// <summary>Base contract so the generic repository can look entities up by key.</summary>
public interface IEntity
{
    int Id { get; set; }
}

public class Restaurant : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Cuisine { get; set; } = "";
    public string Address { get; set; } = "";
    public string? Description { get; set; }

    // One-to-many: a restaurant owns its tables, time slots, menu and reservations.
    public ICollection<DiningTable> Tables { get; set; } = new List<DiningTable>();
    public ICollection<TimeSlot> TimeSlots { get; set; } = new List<TimeSlot>();
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}

public class DiningTable : IEntity
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public string Label { get; set; } = "";
    public int Capacity { get; set; }
    public bool IsActive { get; set; } = true;
}

public class TimeSlot : IEntity
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}
