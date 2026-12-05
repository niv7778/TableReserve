using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Interfaces;

namespace TableReserve.Web.Controllers;

public class HomeController : Controller
{
    private readonly IRestaurantService _restaurants;

    public HomeController(IRestaurantService restaurants) => _restaurants = restaurants;

    public async Task<IActionResult> Index() => View(await _restaurants.SearchAsync(null, null));

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(model: Activity.Current?.Id ?? HttpContext.TraceIdentifier);
}
