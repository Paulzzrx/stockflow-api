using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Stock;
using StockFlow.Domain.Inventory;

namespace StockFlow.Infrastructure.Persistence.Repositories;

internal sealed class StockRepository(StockFlowDbContext context) : IStockRepository
{
    public Task<StockLevel?> GetLevelAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        context.StockLevels.FirstOrDefaultAsync(s => s.ProductId == productId && s.WarehouseId == warehouseId, cancellationToken);

    public async Task<IReadOnlyList<StockLevel>> GetLevelsByProductAsync(Guid productId, CancellationToken cancellationToken = default) =>
        await context.StockLevels.AsNoTracking().Where(s => s.ProductId == productId).OrderBy(s => s.WarehouseId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StockLevel>> GetLevelsAsync(
        Guid warehouseId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken = default) =>
        await context.StockLevels
            .Where(s => s.WarehouseId == warehouseId && productIds.Contains(s.ProductId))
            .ToListAsync(cancellationToken);

    public Task<PagedResult<StockMovement>> GetMovementsAsync(StockMovementCriteria criteria, CancellationToken cancellationToken = default)
    {
        var query = context.StockMovements.AsNoTracking();

        if (criteria.ProductId is { } productId)
        {
            query = query.Where(m => m.ProductId == productId);
        }

        if (criteria.WarehouseId is { } warehouseId)
        {
            query = query.Where(m => m.WarehouseId == warehouseId || m.DestinationWarehouseId == warehouseId);
        }

        if (criteria.Type is { } type)
        {
            query = query.Where(m => m.Type == type);
        }

        return query
            .OrderByDescending(m => m.OccurredAt)
            .ThenByDescending(m => m.Id)
            .ToPagedResultAsync(criteria.Page, criteria.PageSize, cancellationToken);
    }

    public void AddLevel(StockLevel level) => context.StockLevels.Add(level);

    public void AddMovement(StockMovement movement) => context.StockMovements.Add(movement);
}
