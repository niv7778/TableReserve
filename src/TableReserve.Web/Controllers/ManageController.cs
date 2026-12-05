using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;
using TableReserve.Web.Infrastructure;
using TableReserve.Web.Models;

namespace TableReserve.Web.Controllers;

/// <summary>Restaurant management: tables, menu and reservations. Managers see only their own restaurant.</summary>
[Authorize(Roles = Roles.Manager + "," + Roles.Admin)]
public class ManageController : AppController
{
    private readonly IRestaurantService _restaurants;
    private readonly IMenuService _menu;
    private readonly IReportService _reports;

    public ManageController(IRestaurantService restaurants, IMenuService menu, IReportService reports)
    {
        _restaurants = restaurants;
        _menu = menu;
        _reports = reports;
    }

    // ---- Tables -------------------------------------------------------------------------

    public async Task<IActionResult> Tables(int? restaurantId)
    {
        var scope = await ScopeAsync(restaurantId);
        if (scope is null) return Forbid();
        return View(new ManageScopeViewModel<DiningTable>
        {
            Restaurant = scope.Value.Restaurant,
            AllRestaurants = scope.Value.All,
            Rows = await _restaurants.GetTablesAsync(scope.Value.Restaurant.Id)
        });
    }

    [HttpPost]
    public async Task<IActionResult> AddTable(int restaurantId, string label, int capacity)
    {
        try
        {
            await _restaurants.AddTableAsync(restaurantId, label, capacity, Actor);
            TempData["Success"] = $"Table {label} added.";
        }
        catch (BookingException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Tables), new { restaurantId });
    }

    [HttpPost]
    public async Task<IActionResult> SetTableActive(int id, int restaurantId, bool active)
    {
        await _restaurants.SetTableActiveAsync(id, active, Actor);
        return RedirectToAction(nameof(Tables), new { restaurantId });
    }

    // ---- Menu ---------------------------------------------------------------------------

    public async Task<IActionResult> Menu(int? restaurantId)
    {
        var scope = await ScopeAsync(restaurantId);
        if (scope is null) return Forbid();
        return View(new ManageScopeViewModel<MenuItem>
        {
            Restaurant = scope.Value.Restaurant,
            AllRestaurants = scope.Value.All,
            Rows = await _menu.GetMenuAsync(scope.Value.Restaurant.Id, onlyAvailable: false)
        });
    }

    [HttpGet]
    public async Task<IActionResult> MenuCreate(int restaurantId)
    {
        if (!Actor.CanManageRestaurant(restaurantId)) return Forbid();
        return View("MenuForm", new MenuItemFormViewModel
        {
            RestaurantId = restaurantId,
            AllTags = await _menu.GetTagsAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> MenuEdit(int id)
    {
        var item = await _menu.GetItemAsync(id);
        if (item is null) return NotFound();
        if (!Actor.CanManageRestaurant(item.RestaurantId)) return Forbid();

        return View("MenuForm", new MenuItemFormViewModel
        {
            Id = item.Id,
            RestaurantId = item.RestaurantId,
            Name = item.Name,
            Description = item.Description,
            Price = item.Price,
            IsAvailable = item.IsAvailable,
            SelectedTagIds = item.Tags.Select(t => t.Id).ToList(),
            AllTags = await _menu.GetTagsAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> MenuSave(MenuItemFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _menu.SaveItemAsync(new MenuItemInput(
                    vm.Id, vm.RestaurantId, vm.Name, vm.Description, vm.Price, vm.IsAvailable, vm.SelectedTagIds), Actor);
                TempData["Success"] = "Dish saved.";
                return RedirectToAction(nameof(Menu), new { restaurantId = vm.RestaurantId });
            }
            catch (BookingException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        vm.AllTags = await _menu.GetTagsAsync();
        return View("MenuForm", vm);
    }

    [HttpPost]
    public async Task<IActionResult> MenuDelete(int id, int restaurantId)
    {
        await _menu.DeleteItemAsync(id, Actor);
        TempData["Success"] = "Dish removed.";
        return RedirectToAction(nameof(Menu), new { restaurantId });
    }

    // ---- Reservations (backed by the vw_ReservationSummary SQL view) --------------------

    public async Task<IActionResult> Reservations(int? restaurantId)
    {
        var scope = await ScopeAsync(restaurantId);
        if (scope is null) return Forbid();
        return View(new ManageScopeViewModel<ReservationSummary>
        {
            Restaurant = scope.Value.Restaurant,
            AllRestaurants = scope.Value.All,
            Rows = await _reports.GetSummariesAsync(Actor, scope.Value.Restaurant.Id)
        });
    }

    /// <summary>Managers are pinned to their restaurant; admins may choose any.</summary>
    private async Task<(Restaurant Restaurant, IReadOnlyList<Restaurant> All)?> ScopeAsync(int? requested)
    {
        var all = await _restaurants.SearchAsync(null, null);
        var id = Actor.IsAdmin ? requested ?? all.FirstOrDefault()?.Id : Actor.RestaurantId;
        var restaurant = id is null ? null : all.FirstOrDefault(r => r.Id == id);
        if (restaurant is null) return null;
        return (restaurant, Actor.IsAdmin ? all : Array.Empty<Restaurant>());
    }
}
