using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Domain.Common;

namespace StockFlow.Infrastructure.Persistence.Repositories;

internal abstract class Repository<TEntity>(StockFlowDbContext context) : IRepository<TEntity>
    where TEntity : Entity
{
    protected StockFlowDbContext Context { get; } = context;

    protected DbSet<TEntity> Set => Context.Set<TEntity>();

    /// <summary>
    /// Base query used to load an aggregate, including the navigations it needs.
    /// </summary>
    protected virtual IQueryable<TEntity> Query => Set;

    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Query.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(predicate, cancellationToken);

    public void Add(TEntity entity) => Set.Add(entity);

    public void Remove(TEntity entity) => Set.Remove(entity);
}
