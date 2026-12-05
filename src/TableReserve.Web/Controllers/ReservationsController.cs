using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;
using TableReserve.Web.Infrastructure;
using TableReserve.Web.Models;

namespace TableReserve.Web.Controllers;

[Authorize]
public class ReservationsController : AppController
{
    private const string PartySizeKey = "PartySize";
    private const string DateKey = "BookDate";

    private readonly IReservationService _reservations;
    private readonly IRestaurantService _restaurants;
    private readonly IMenuService _menu;

    public ReservationsController(IReservationService reservations, IRestaurantService restaurants, IMenuService menu)
    {
        _reservations = reservations;
        _restaurants = restaurants;
        _menu = menu;
    }

    [HttpGet("reservations")]
    public async Task<IActionResult> My() => View(await _reservations.GetForUserAsync(Actor.UserId));

    // Attribute route with the custom {partysize} constraint: /restaurants/2/book/4
    [HttpGet("restaurants/{restaurantId:int}/book/{partySize:partysize?}")]
    public async Task<IActionResult> Book(int restaurantId, int? partySize)
    {
        var restaurant = await _restaurants.GetAsync(restaurantId);
        if (restaurant is null) return NotFound();

        // Session remembers the diner's last choices between visits.
        var vm = new ReservationFormViewModel
        {
            RestaurantId = restaurantId,
            RestaurantName = restaurant.Name,
            PartySize = partySize ?? HttpContext.Session.GetInt32(PartySizeKey) ?? 2
        };
        if (DateTime.TryParse(HttpContext.Session.GetString(DateKey), out var saved) && saved.Date >= DateTime.Today)
            vm.Date = saved.Date;

        return View(vm);
    }

    /// <summary>Ajax: which tables are free, per time slot, for a date and party size.</summary>
    [HttpGet("reservations/availability")]
    public async Task<IActionResult> Availability(int restaurantId, DateTime date, int partySize)
    {
        var slots = await _reservations.GetAvailabilityAsync(restaurantId, DateOnly.FromDateTime(date), partySize);
        HttpContext.Session.SetInt32(PartySizeKey, partySize);
        HttpContext.Session.SetString(DateKey, date.ToString("yyyy-MM-dd"));
        return PartialView("_Availability", slots);
    }

    /// <summary>Remote validation target: is this table still free for that slot?</summary>
    [AcceptVerbs("GET", "POST", Route = "reservations/check-table")]
    public async Task<IActionResult> CheckTable(int restaurantId, int? timeSlotId, DateTime date, int partySize, int? diningTableId)
    {
        if (timeSlotId is null || diningTableId is null) return Json(true); // [Required] reports these
        try
        {
            var slots = await _reservations.GetAvailabilityAsync(restaurantId, DateOnly.FromDateTime(date), partySize);
            var free = slots.Any(s => s.Slot.Id == timeSlotId && s.Tables.Any(t => t.Id == diningTableId));
            return Json(free ? true : "That table is no longer available for the selected slot.");
        }
        catch (BookingException ex)
        {
            return Json(ex.Message);
        }
    }

    [HttpPost("reservations/create")]
    public async Task<IActionResult> Create(ReservationFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var reservation = await _reservations.CreateAsync(new CreateReservationCommand(
                    vm.RestaurantId, vm.DiningTableId!.Value, vm.TimeSlotId!.Value,
                    DateOnly.FromDateTime(vm.Date), vm.PartySize, Actor.UserId, vm.Notes));

                TempData["Success"] = "Table booked! You can pre-order dishes below.";
                return RedirectToAction(nameof(Details), new { id = reservation.Id });
            }
            catch (BookingException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        var restaurant = await _restaurants.GetAsync(vm.RestaurantId);
        if (restaurant is null) return NotFound();
        vm.RestaurantName = restaurant.Name;
        try
        {
            vm.Availability = await _reservations.GetAvailabilityAsync(vm.RestaurantId, DateOnly.FromDateTime(vm.Date), vm.PartySize);
        }
        catch (BookingException) { /* party size was invalid; the form already shows that error */ }

        return View("Book", vm);
    }

    [HttpGet("reservations/{id:int}")]
    public async Task<IActionResult> Details(int id) => View(await _reservations.GetDetailsAsync(id, Actor));

    [HttpPost("reservations/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        await _reservations.CancelAsync(id, Actor);
        TempData["Success"] = "Reservation cancelled.";
        return RedirectToAction(nameof(My));
    }

    [HttpGet("reservations/{id:int}/preorder")]
    public async Task<IActionResult> PreOrder(int id)
    {
        var details = await _reservations.GetDetailsAsync(id, Actor);
        return View(new PreOrderViewModel
        {
            Details = details,
            Menu = await _menu.GetMenuAsync(details.Reservation.RestaurantId),
            Quantities = details.PreOrders.ToDictionary(p => p.MenuItemId, p => p.Quantity)
        });
    }

    [HttpPost("reservations/{id:int}/preorder")]
    public async Task<IActionResult> PreOrder(int id, Dictionary<int, int> quantities)
    {
        await _reservations.SavePreOrderAsync(id, Actor, quantities ?? new Dictionary<int, int>());
        TempData["Success"] = "Pre-order saved.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
