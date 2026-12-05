namespace TableReserve.Core.Entities;

public static class Roles
{
    public const string Diner = "Diner";
    public const string Manager = "Manager";
    public const string Admin = "Admin";
}

public class AppUser : IEntity
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Diner;

    /// <summary>Set for managers: the one restaurant they run.</summary>
    public int? RestaurantId { get; set; }
}
