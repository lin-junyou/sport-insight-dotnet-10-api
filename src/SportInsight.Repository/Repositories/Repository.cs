using Microsoft.EntityFrameworkCore;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class Repository<T> : IRepository<T>
    where T : class
{
    protected readonly AppDbContext Db;
    protected DbSet<T> Set => Db.Set<T>();

    public Repository(AppDbContext db) => Db = db;

    public virtual async Task<T?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) => await Set.FindAsync([id], cancellationToken);

    public virtual async Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) => await GetByIdAsync(id, cancellationToken) is not null;

    public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default) =>
        await Set.AddAsync(entity, cancellationToken);

    public virtual void Update(T entity) => Set.Update(entity);

    public virtual void Remove(T entity) => Set.Remove(entity);
}
