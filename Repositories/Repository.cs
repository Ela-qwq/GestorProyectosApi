using System.Linq.Expressions;
using GestorProyectosAPI.Data;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    protected readonly AppDbContext _db;
    protected readonly DbSet<T> _set;

    public Repository(AppDbContext db)
    {
        _db = db;
        _set = db.Set<T>();
    }

    public async Task<T?> GetByIdAsync(params object[] keys) => await _set.FindAsync(keys);

    public IQueryable<T> Query(bool tracking = true) =>
        tracking ? _set.AsQueryable() : _set.AsNoTracking();

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate) => _set.AnyAsync(predicate);

    public async Task AddAsync(T entity) => await _set.AddAsync(entity);

    public void Update(T entity) => _set.Update(entity);

    public void Remove(T entity) => _set.Remove(entity);

    public Task<int> SaveChangesAsync() => _db.SaveChangesAsync();
}
