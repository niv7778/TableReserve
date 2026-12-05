using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TableReserve.Core.Interfaces;
using TableReserve.Core.Models;

namespace TableReserve.Data;

public class ReportRepository : IReportRepository
{
    private readonly AppDbContext _db;

    public ReportRepository(AppDbContext db) => _db = db;

    /// <summary>Calls the stored procedure dbo.usp_PeakHourReport.</summary>
    public async Task<IReadOnlyList<PeakHourRow>> GetPeakHoursAsync(int? restaurantId, DateOnly from, DateOnly to)
    {
        var parameters = new[]
        {
            new SqlParameter("@RestaurantId", SqlDbType.Int) { Value = (object?)restaurantId ?? DBNull.Value },
            new SqlParameter("@From", SqlDbType.Date) { Value = from.ToDateTime(TimeOnly.MinValue) },
            new SqlParameter("@To", SqlDbType.Date) { Value = to.ToDateTime(TimeOnly.MinValue) }
        };

        return await _db.PeakHourRows
            .FromSqlRaw("EXEC dbo.usp_PeakHourReport @RestaurantId, @From, @To", parameters)
            .ToListAsync();
    }

    /// <summary>Reads the SQL view dbo.vw_ReservationSummary, newest first.</summary>
    public async Task<IReadOnlyList<ReservationSummary>> GetSummariesAsync(int? restaurantId, int take) =>
        await _db.ReservationSummaries
            .Where(s => restaurantId == null || s.RestaurantId == restaurantId)
            .OrderByDescending(s => s.Date).ThenByDescending(s => s.StartTime)
            .Take(take)
            .ToListAsync();
}
