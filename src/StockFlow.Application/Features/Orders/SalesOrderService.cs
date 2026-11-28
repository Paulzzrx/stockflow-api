using System.Security.Cryptography;
using StockFlow.Application.Abstractions;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Inventory;
using StockFlow.Domain.Orders;

namespace StockFlow.Application.Features.Orders;

/// <summary>
/// Orchestrates the order lifecycle. The order enforces its own state machine;
/// this service applies the matching stock effects:
/// confirm reserves stock, ship issues reserved stock, cancel releases a reservation.
/// </summary>
public sealed class SalesOrderService(
    ISalesOrderRepository orders,
    IProductRepository products,
    IWarehouseRepository warehouses,
    IStockRepository stock,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result<SalesOrderDto>> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (!await warehouses.ExistsAsync(w => w.Id == request.WarehouseId, cancellationToken))
        {
            return Error.Validation("warehouseId", $"Warehouse '{request.WarehouseId}' does not exist.");
        }

        var productIds = request.Lines.Select(line => line.ProductId).Distinct().ToList();
        var catalog = (await products.GetByIdsAsync(productIds, cancellationToken)).ToDictionary(p => p.Id);

        var order = new SalesOrder(GenerateOrderNumber(), request.CustomerName, request.WarehouseId);
        foreach (var line in request.Lines)
        {
            if (!catalog.TryGetValue(line.ProductId, out var product) || !product.IsActive)
            {
                return Error.Validation("lines", $"Product '{line.ProductId}' does not exist or is inactive.");
            }

            order.AddLine(product.Id, product.Sku, product.Name, product.UnitPrice, line.Quantity);
        }

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return order.ToDto();
    }

    public async Task<Result<SalesOrderDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken);
        return order is null ? Error.NotFound("Order", id) : order.ToDto();
    }

    public async Task<PagedResult<SalesOrderDto>> ListAsync(SalesOrderListQuery query, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);
        var result = await orders.ListAsync(query.Status, page, pageSize, cancellationToken);
        return result.Map(order => order.ToDto());
    }

    public async Task<Result<SalesOrderDto>> ConfirmAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return Error.NotFound("Order", id);
        }

        order.Confirm(clock.UtcNow);
        var levels = await GetLevelsAsync(order, cancellationToken);
        foreach (var line in order.Lines)
        {
            var level = levels.GetValueOrDefault(line.ProductId)
                ?? throw new InsufficientStockException(line.ProductId, order.WarehouseId, line.Quantity, 0);
            level.Reserve(line.Quantity);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    public async Task<Result<SalesOrderDto>> ShipAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return Error.NotFound("Order", id);
        }

        var now = clock.UtcNow;
        var userId = currentUser.RequireUserId();
        order.Ship(now);
        var levels = await GetLevelsAsync(order, cancellationToken);
        foreach (var line in order.Lines)
        {
            levels[line.ProductId].ShipReserved(line.Quantity);
            stock.AddMovement(StockMovement.Issue(
                line.ProductId,
                order.WarehouseId,
                line.Quantity,
                $"Shipped sales order {order.OrderNumber}",
                order.OrderNumber,
                userId,
                now));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    public async Task<Result<SalesOrderDto>> CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return Error.NotFound("Order", id);
        }

        var hadReservation = order.Cancel(clock.UtcNow);
        if (hadReservation)
        {
            var levels = await GetLevelsAsync(order, cancellationToken);
            foreach (var line in order.Lines)
            {
                levels[line.ProductId].ReleaseReservation(line.Quantity);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return order.ToDto();
    }

    private async Task<Dictionary<Guid, StockLevel>> GetLevelsAsync(SalesOrder order, CancellationToken cancellationToken)
    {
        var productIds = order.Lines.Select(line => line.ProductId).ToList();
        var levels = await stock.GetLevelsAsync(order.WarehouseId, productIds, cancellationToken);
        return levels.ToDictionary(level => level.ProductId);
    }

    private string GenerateOrderNumber() =>
        $"SO-{clock.UtcNow:yyyyMMdd}-{RandomNumberGenerator.GetHexString(8)}";
}
