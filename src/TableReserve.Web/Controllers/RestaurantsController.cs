using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Interfaces;
using TableReserve.Web.Infrastructure;
using TableReserve.Web.Models;

namespace TableReserve.Web.Controllers;

public class RestaurantsController : Controller
{
    private readonly IRestaurantService _restaurants;

    public RestaurantsController(IRestaurantService restaurants) => _restaurants = restaurants;

    /// <summary>Ajax search: the same action returns a full page, or just the list for XHR requests.</summary>
    public async Task<IActionResult> Index(string? q, string? cuisine)
    {
        var model = new RestaurantListViewModel
        {
            Query = q,
            Cuisine = cuisine,
            Restaurants = await _restaurants.SearchAsync(q, cuisine),
            Cuisines = await _restaurants.GetCuisinesAsync()
        };

        return Request.IsAjax() ? PartialView("_RestaurantList", model.Restaurants) : View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        var restaurant = await _restaurants.GetAsync(id);
        return restaurant is null ? NotFound() : View(restaurant);
    }
}
