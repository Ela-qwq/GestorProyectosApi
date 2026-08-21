using System.Linq.Expressions;

namespace GestorProyectosAPI.Repositories;

// Repositorio genérico: abstrae el acceso a datos por encima de EF Core.
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(params object[] keys);
    IQueryable<T> Query(bool tracking = true);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
    Task<int> SaveChangesAsync();
}
