using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Interfaces;
using TableReserve.Web.Infrastructure;
using TableReserve.Web.Models;

namespace TableReserve.Web.Controllers;

public class MenuController : Controller
{
    private readonly IMenuService _menu;
    private readonly IRestaurantService _restaurants;

    public MenuController(IMenuService menu, IRestaurantService restaurants)
    {
        _menu = menu;
        _restaurants = restaurants;
    }

    /// <summary>Routed as /menu/{restaurantId:int}. Ajax requests get only the filtered dish list.</summary>
    public async Task<IActionResult> Index(int restaurantId, int[]? tagIds, string? q)
    {
        var restaurant = await _restaurants.GetAsync(restaurantId);
        if (restaurant is null) return NotFound();

        var selected = tagIds ?? Array.Empty<int>();
        var items = await _menu.GetMenuAsync(restaurantId, selected, q);

        if (Request.IsAjax()) return PartialView("_MenuItems", items);

        return View(new MenuViewModel
        {
            Restaurant = restaurant,
            Items = items,
            Tags = await _menu.GetTagsAsync(),
            SelectedTagIds = selected,
            Query = q
        });
    }
}
