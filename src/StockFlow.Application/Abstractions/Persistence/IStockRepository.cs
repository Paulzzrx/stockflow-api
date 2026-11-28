using StockFlow.Application.Common;
using StockFlow.Application.Features.Stock;
using StockFlow.Domain.Inventory;

namespace StockFlow.Application.Abstractions.Persistence;

public interface IStockRepository
{
    Task<StockLevel?> GetLevelAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockLevel>> GetLevelsByProductAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockLevel>> GetLevelsAsync(
        Guid warehouseId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken = default);

    Task<PagedResult<StockMovement>> GetMovementsAsync(StockMovementCriteria criteria, CancellationToken cancellationToken = default);

    void AddLevel(StockLevel level);

    void AddMovement(StockMovement movement);
}
