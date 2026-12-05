using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TableReserve.Core.Entities;
using TableReserve.Core.Interfaces;
using TableReserve.Web.Infrastructure;
using TableReserve.Web.Models;

namespace TableReserve.Web.Controllers;

[Authorize(Roles = Roles.Manager + "," + Roles.Admin)]
public class ReportsController : AppController
{
    private readonly IReportService _reports;
    private readonly IRestaurantService _restaurants;
    private readonly ICsvExportService _csv;

    public ReportsController(IReportService reports, IRestaurantService restaurants, ICsvExportService csv)
    {
        _reports = reports;
        _restaurants = restaurants;
        _csv = csv;
    }

    public async Task<IActionResult> PeakHours(DateTime? from, DateTime? to, int? restaurantId)
    {
        var (start, end) = Range(from, to);
        return View(new PeakHoursViewModel
        {
            From = start.ToDateTime(TimeOnly.MinValue),
            To = end.ToDateTime(TimeOnly.MinValue),
            RestaurantId = restaurantId,
            AllRestaurants = Actor.IsAdmin ? await _restaurants.SearchAsync(null, null) : Array.Empty<Restaurant>(),
            Rows = await _reports.GetPeakHoursAsync(Actor, start, end, restaurantId)
        });
    }

    public async Task<IActionResult> PeakHoursCsv(DateTime? from, DateTime? to, int? restaurantId)
    {
        var (start, end) = Range(from, to);
        var rows = await _reports.GetPeakHoursAsync(Actor, start, end, restaurantId);
        return File(_csv.ExportPeakHours(rows), "text/csv", $"peak-hours-{start:yyyyMMdd}-{end:yyyyMMdd}.csv");
    }

    private static (DateOnly Start, DateOnly End) Range(DateTime? from, DateTime? to)
    {
        var end = DateOnly.FromDateTime(to ?? DateTime.Today);
        var start = DateOnly.FromDateTime(from ?? DateTime.Today.AddDays(-30));
        return (start, end);
    }
}
