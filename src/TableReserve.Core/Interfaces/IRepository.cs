using System.Linq.Expressions;
using TableReserve.Core.Entities;
using TableReserve.Core.Models;

namespace TableReserve.Core.Interfaces;

/// <summary>
/// Generic repository. Reads return materialised lists so the service layer never
/// depends on EF Core and can be unit-tested against in-memory fakes.
/// </summary>
public interface IRepository<T> where T : class, IEntity
{
    Task<T?> GetByIdAsync(int id, params Expression<Func<T, object>>[] includes);
    Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>>? filter = null, params Expression<Func<T, object>>[] includes);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task SaveChangesAsync();
}

/// <summary>Reads backed by SQL objects (stored procedure and view) rather than entities.</summary>
public interface IReportRepository
{
    Task<IReadOnlyList<PeakHourRow>> GetPeakHoursAsync(int? restaurantId, DateOnly from, DateOnly to);
    Task<IReadOnlyList<ReservationSummary>> GetSummariesAsync(int? restaurantId, int take);
}
