using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;

namespace TableReserve.Core.Services;

public class ReportService : IReportService
{
    private readonly IReportRepository _reports;

    public ReportService(IReportRepository reports) => _reports = reports;

    public async Task<IReadOnlyList<PeakHourRow>> GetPeakHoursAsync(
        UserContext actor, DateOnly from, DateOnly to, int? restaurantId)
    {
        if (from > to) throw new BookingException("The start date must be on or before the end date.");
        if (to.DayNumber - from.DayNumber > 366) throw new BookingException("Please choose a range of one year or less.");

        return await _reports.GetPeakHoursAsync(ScopeFor(actor, restaurantId), from, to);
    }

    public async Task<IReadOnlyList<ReservationSummary>> GetSummariesAsync(UserContext actor, int? restaurantId) =>
        await _reports.GetSummariesAsync(ScopeFor(actor, restaurantId), 200);

    /// <summary>Managers only ever see their own restaurant; admins may pick one or see all (null).</summary>
    private static int? ScopeFor(UserContext actor, int? requested)
    {
        if (!actor.IsStaff) throw new UnauthorizedAccessException("Reports are for managers and admins.");
        if (actor.IsAdmin) return requested;
        return actor.RestaurantId ?? throw new UnauthorizedAccessException("This manager has no restaurant.");
    }
}
