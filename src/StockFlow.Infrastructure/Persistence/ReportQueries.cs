using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Features.Reports;
using StockFlow.Domain.Orders;

namespace StockFlow.Infrastructure.Persistence;

internal sealed class ReportQueries(StockFlowDbContext context) : IReportQueries
{
    public async Task<IReadOnlyList<LowStockItemDto>> GetLowStockAsync(CancellationToken cancellationToken = default)
    {
        var items = await context.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .Select(p => new
            {
                Product = p,
                OnHand = context.StockLevels.Where(s => s.ProductId == p.Id).Sum(s => (int?)s.QuantityOnHand) ?? 0,
                Reserved = context.StockLevels.Where(s => s.ProductId == p.Id).Sum(s => (int?)s.QuantityReserved) ?? 0,
            })
            .Where(x => x.OnHand <= x.Product.ReorderLevel)
            .OrderBy(x => x.Product.Sku)
            .Select(x => new { x.Product.Id, x.Product.Sku, x.Product.Name, x.Product.ReorderLevel, x.OnHand, x.Reserved })
            .ToListAsync(cancellationToken);

        return items
            .Select(x => new LowStockItemDto(x.Id, x.Sku, x.Name, x.ReorderLevel, x.OnHand, x.OnHand - x.Reserved))
            .ToList();
    }

    public async Task<IReadOnlyList<StockValuationRow>> GetStockValuationRowsAsync(CancellationToken cancellationToken = default)
    {
        var rows = await (
                from level in context.StockLevels.AsNoTracking()
                join warehouse in context.Warehouses on level.WarehouseId equals warehouse.Id
                join product in context.Products on level.ProductId equals product.Id
                where level.QuantityOnHand > 0
                select new { warehouse.Id, warehouse.Code, warehouse.Name, level.QuantityOnHand, product.UnitPrice })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new StockValuationRow(r.Id, r.Code, r.Name, r.QuantityOnHand, r.UnitPrice)).ToList();
    }

    public async Task<IReadOnlyList<ShippedLineRow>> GetShippedLinesAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        var rows = await (
                from line in context.SalesOrderLines.AsNoTracking()
                join order in context.SalesOrders on line.SalesOrderId equals order.Id
                where order.Status == SalesOrderStatus.Shipped && order.ShippedAt >= fromUtc && order.ShippedAt < toUtc
                select new { line.ProductId, line.ProductSku, line.ProductName, line.Quantity, line.UnitPrice })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new ShippedLineRow(r.ProductId, r.ProductSku, r.ProductName, r.Quantity, r.UnitPrice)).ToList();
    }
}
