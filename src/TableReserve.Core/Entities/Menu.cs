namespace TableReserve.Core.Entities;

public class MenuItem : IEntity
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;

    // Many-to-many with DietaryTag (join table MenuItemDietaryTags).
    public ICollection<DietaryTag> Tags { get; set; } = new List<DietaryTag>();
}

public class DietaryTag : IEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
}
