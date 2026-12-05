using System.Linq.Expressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TableReserve.Core.Entities;
using TableReserve.Core.Exceptions;
using TableReserve.Core.Interfaces;

namespace TableReserve.Data;

public class Repository<T> : IRepository<T> where T : class, IEntity
{
    private readonly AppDbContext _db;
    private readonly DbSet<T> _set;

    public Repository(AppDbContext db)
    {
        _db = db;
        _set = db.Set<T>();
    }

    private IQueryable<T> Query(Expression<Func<T, object>>[] includes)
    {
        IQueryable<T> query = _set;
        foreach (var include in includes) query = query.Include(include);
        return query;
    }

    public async Task<T?> GetByIdAsync(int id, params Expression<Func<T, object>>[] includes) =>
        await Query(includes).FirstOrDefaultAsync(e => e.Id == id);

    public async Task<IReadOnlyList<T>> ListAsync(
        Expression<Func<T, bool>>? filter = null, params Expression<Func<T, object>>[] includes)
    {
        var query = Query(includes);
        if (filter is not null) query = query.Where(filter);
        return await query.ToListAsync();
    }

    public async Task AddAsync(T entity) => await _set.AddAsync(entity);

    public void Update(T entity)
    {
        // Tracked entities are already change-tracked; only attach detached ones.
        if (_db.Entry(entity).State == EntityState.Detached) _set.Update(entity);
    }

    public void Remove(T entity) => _set.Remove(entity);

    public async Task SaveChangesAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
        }
        // 2601 / 2627 = unique index / constraint violation (e.g. two diners grabbing the same table).
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new BookingException("Someone just took that table. Please pick another one.");
        }
    }
}
