using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Entities;
using TableReserve.Core.Models;
using TableReserve.Core.Services;

namespace TableReserve.Web.Models;

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required, StringLength(120), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password), Compare(nameof(Password)), Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";
}

public class RestaurantListViewModel
{
    public IReadOnlyList<Restaurant> Restaurants { get; set; } = Array.Empty<Restaurant>();
    public IReadOnlyList<string> Cuisines { get; set; } = Array.Empty<string>();
    public string? Query { get; set; }
    public string? Cuisine { get; set; }
}

/// <summary>
/// Booking form. Demonstrates: Data Annotations, a custom attribute ([FutureOrToday]),
/// IValidatableObject (cross-field rules) and Remote validation (table still free?).
/// </summary>
public class ReservationFormViewModel : IValidatableObject
{
    [Required]
    public int RestaurantId { get; set; }

    public string? RestaurantName { get; set; }

    [Required, Range(1, ReservationService.MaxPartySize, ErrorMessage = "Party size must be between 1 and 20.")]
    [Display(Name = "Party size")]
    public int PartySize { get; set; } = 2;

    [Required, DataType(DataType.Date), FutureOrToday]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateTime Date { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Please choose a time slot.")]
    [Display(Name = "Time slot")]
    public int? TimeSlotId { get; set; }

    [Required(ErrorMessage = "Please choose a table.")]
    [Remote("CheckTable", "Reservations", HttpMethod = "GET",
        AdditionalFields = nameof(RestaurantId) + "," + nameof(TimeSlotId) + "," + nameof(Date) + "," + nameof(PartySize),
        ErrorMessage = "That table is no longer available for the selected slot.")]
    [Display(Name = "Table")]
    public int? DiningTableId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    /// <summary>Rendered server-side after a failed POST so the slot picker survives.</summary>
    public IReadOnlyList<SlotAvailability>? Availability { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Date.Date > DateTime.Today.AddDays(90))
            yield return new ValidationResult(
                "Reservations can be made at most 90 days ahead.", new[] { nameof(Date) });

        if (PartySize > 12 && string.IsNullOrWhiteSpace(Notes))
            yield return new ValidationResult(
                "For parties larger than 12 please tell us in the notes how you would like to be seated.",
                new[] { nameof(Notes) });
    }
}

public class PreOrderViewModel
{
    public ReservationDetails Details { get; set; } = null!;
    public IReadOnlyList<MenuItem> Menu { get; set; } = Array.Empty<MenuItem>();
    public Dictionary<int, int> Quantities { get; set; } = new();
}

public class MenuViewModel
{
    public Restaurant Restaurant { get; set; } = null!;
    public IReadOnlyList<MenuItem> Items { get; set; } = Array.Empty<MenuItem>();
    public IReadOnlyList<DietaryTag> Tags { get; set; } = Array.Empty<DietaryTag>();
    public int[] SelectedTagIds { get; set; } = Array.Empty<int>();
    public string? Query { get; set; }
}

public class MenuItemFormViewModel
{
    public int? Id { get; set; }

    [Required]
    public int RestaurantId { get; set; }

    [Required, StringLength(120)]
    public string Name { get; set; } = "";

    [StringLength(500)]
    public string? Description { get; set; }

    [Range(0.5, 500, ErrorMessage = "Price must be between 0.50 and 500.")]
    [DataType(DataType.Currency)]
    public decimal Price { get; set; } = 10m;

    [Display(Name = "Available")]
    public bool IsAvailable { get; set; } = true;

    public List<int> SelectedTagIds { get; set; } = new();

    public IReadOnlyList<DietaryTag> AllTags { get; set; } = Array.Empty<DietaryTag>();
}

public class ManageScopeViewModel<T>
{
    public Restaurant Restaurant { get; set; } = null!;
    public IReadOnlyList<Restaurant> AllRestaurants { get; set; } = Array.Empty<Restaurant>();
    public IReadOnlyList<T> Rows { get; set; } = Array.Empty<T>();
}

public class PeakHoursViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int? RestaurantId { get; set; }
    public IReadOnlyList<Restaurant> AllRestaurants { get; set; } = Array.Empty<Restaurant>();
    public IReadOnlyList<PeakHourRow> Rows { get; set; } = Array.Empty<PeakHourRow>();
}
