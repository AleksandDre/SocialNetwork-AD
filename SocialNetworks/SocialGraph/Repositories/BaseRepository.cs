using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SocialNetwork.SocialGraph.Entities.Interfaces;
using SocialNetwork.SocialGraph.Repositories.Database;

namespace SocialNetwork.SocialGraph.Repositories;

public abstract class BaseRepository<TEntity>(SocialGraphDbContext context)
    : IBaseRepository<TEntity> where TEntity : class
{
    protected readonly SocialGraphDbContext Context = context;
    protected readonly DbSet<TEntity> DbSet = context.Set<TEntity>();

    public virtual async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await DbSet.FindAsync([id], ct);

    public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken ct = default) =>
        await DbSet.AsNoTracking().ToListAsync(ct);

    public virtual async Task<IReadOnlyList<TEntity>> FindAsync(
        Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
        await DbSet.AsNoTracking().Where(predicate).ToListAsync(ct);

    public virtual Task<TEntity?> FirstOrDefaultAsync(
        Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(predicate, ct);

    public virtual Task<bool> AnyAsync(
        Expression<Func<TEntity, bool>> predicate, CancellationToken ct = default) =>
        DbSet.AnyAsync(predicate, ct);

    public virtual Task<int> CountAsync(
        Expression<Func<TEntity, bool>>? predicate = null, CancellationToken ct = default) =>
        predicate is null ? DbSet.CountAsync(ct) : DbSet.CountAsync(predicate, ct);

    public virtual async Task AddAsync(TEntity entity, CancellationToken ct = default) =>
        await DbSet.AddAsync(entity, ct);

    public virtual Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken ct = default) =>
        DbSet.AddRangeAsync(entities, ct);

    public virtual void Update(TEntity entity) => DbSet.Update(entity);
    public virtual void Remove(TEntity entity) => DbSet.Remove(entity);
    public virtual void RemoveRange(IEnumerable<TEntity> entities) => DbSet.RemoveRange(entities);
}
