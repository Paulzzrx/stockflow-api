using StockFlow.Application.Abstractions;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Inventory;

namespace StockFlow.Application.Features.Stock;

/// <summary>
/// Applies stock operations. Each operation updates the affected stock levels and appends
/// one ledger movement in the same unit of work, so the ledger and the balances never diverge.
/// </summary>
public sealed class StockService(
    IStockRepository stock,
    IProductRepository products,
    IWarehouseRepository warehouses,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result<StockMovementDto>> ReceiveAsync(ReceiveStockRequest request, CancellationToken cancellationToken = default)
    {
        var error = await EnsureExistsAsync(request.ProductId, [request.WarehouseId], cancellationToken);
        if (error is not null)
        {
            return error;
        }

        var level = await GetOrCreateLevelAsync(request.ProductId, request.WarehouseId, cancellationToken);
        level.Increase(request.Quantity);

        return await AppendAsync(
            StockMovement.Receipt(
                request.ProductId, request.WarehouseId, request.Quantity, request.Reason, request.Reference, currentUser.RequireUserId(), clock.UtcNow),
            cancellationToken);
    }

    public async Task<Result<StockMovementDto>> IssueAsync(IssueStockRequest request, CancellationToken cancellationToken = default)
    {
        var error = await EnsureExistsAsync(request.ProductId, [request.WarehouseId], cancellationToken);
        if (error is not null)
        {
            return error;
        }

        var level = await GetOrCreateLevelAsync(request.ProductId, request.WarehouseId, cancellationToken);
        level.Decrease(request.Quantity);

        return await AppendAsync(
            StockMovement.Issue(
                request.ProductId, request.WarehouseId, request.Quantity, request.Reason, request.Reference, currentUser.RequireUserId(), clock.UtcNow),
            cancellationToken);
    }

    public async Task<Result<StockMovementDto>> AdjustAsync(AdjustStockRequest request, CancellationToken cancellationToken = default)
    {
        var error = await EnsureExistsAsync(request.ProductId, [request.WarehouseId], cancellationToken);
        if (error is not null)
        {
            return error;
        }

        var level = await GetOrCreateLevelAsync(request.ProductId, request.WarehouseId, cancellationToken);
        if (request.QuantityChange > 0)
        {
            level.Increase(request.QuantityChange);
        }
        else
        {
            level.Decrease(-request.QuantityChange);
        }

        return await AppendAsync(
            StockMovement.Adjustment(
                request.ProductId, request.WarehouseId, request.QuantityChange, request.Reason, currentUser.RequireUserId(), clock.UtcNow),
            cancellationToken);
    }

    public async Task<Result<StockMovementDto>> TransferAsync(TransferStockRequest request, CancellationToken cancellationToken = default)
    {
        var error = await EnsureExistsAsync(
            request.ProductId, [request.SourceWarehouseId, request.DestinationWarehouseId], cancellationToken);
        if (error is not null)
        {
            return error;
        }

        var source = await GetOrCreateLevelAsync(request.ProductId, request.SourceWarehouseId, cancellationToken);
        var destination = await GetOrCreateLevelAsync(request.ProductId, request.DestinationWarehouseId, cancellationToken);
        source.Decrease(request.Quantity);
        destination.Increase(request.Quantity);

        return await AppendAsync(
            StockMovement.Transfer(
                request.ProductId,
                request.SourceWarehouseId,
                request.DestinationWarehouseId,
                request.Quantity,
                request.Reason,
                currentUser.RequireUserId(),
                clock.UtcNow),
            cancellationToken);
    }

    public async Task<PagedResult<StockMovementDto>> ListMovementsAsync(
        StockMovementListQuery query, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);
        var criteria = new StockMovementCriteria(query.ProductId, query.WarehouseId, query.Type, page, pageSize);
        var movements = await stock.GetMovementsAsync(criteria, cancellationToken);
        return movements.Map(movement => movement.ToDto());
    }

    private async Task<Error?> EnsureExistsAsync(
        Guid productId, IReadOnlyList<Guid> warehouseIds, CancellationToken cancellationToken)
    {
        if (!await products.ExistsAsync(p => p.Id == productId, cancellationToken))
        {
            return Error.NotFound("Product", productId);
        }

        foreach (var warehouseId in warehouseIds)
        {
            if (!await warehouses.ExistsAsync(w => w.Id == warehouseId, cancellationToken))
            {
                return Error.NotFound("Warehouse", warehouseId);
            }
        }

        return null;
    }

    private async Task<StockLevel> GetOrCreateLevelAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken)
    {
        var level = await stock.GetLevelAsync(productId, warehouseId, cancellationToken);
        if (level is not null)
        {
            return level;
        }

        level = new StockLevel(productId, warehouseId);
        stock.AddLevel(level);
        return level;
    }

    private async Task<Result<StockMovementDto>> AppendAsync(StockMovement movement, CancellationToken cancellationToken)
    {
        stock.AddMovement(movement);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return movement.ToDto();
    }
}
