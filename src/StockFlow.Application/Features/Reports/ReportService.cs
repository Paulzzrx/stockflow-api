using StockFlow.Application.Abstractions;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Common;

namespace StockFlow.Application.Features.Reports;

public sealed class ReportService(IReportQueries queries, IClock clock)
{
    public const int DefaultTop = 10;
    public const int MaxTop = 50;
    public const int DefaultPeriodDays = 30;

    public Task<IReadOnlyList<LowStockItemDto>> GetLowStockAsync(CancellationToken cancellationToken = default) =>
        queries.GetLowStockAsync(cancellationToken);

    /// <summary>
    /// Values the quantity on hand at the current unit price of each product, grouped per warehouse.
    /// </summary>
    public async Task<InventoryValuationDto> GetInventoryValuationAsync(CancellationToken cancellationToken = default)
    {
        var rows = await queries.GetStockValuationRowsAsync(cancellationToken);
        var warehouses = rows
            .GroupBy(row => (row.WarehouseId, row.WarehouseCode, row.WarehouseName))
            .Select(group => new WarehouseValuationDto(
                group.Key.WarehouseId,
                group.Key.WarehouseCode,
                group.Key.WarehouseName,
                group.Sum(row => row.QuantityOnHand),
                group.Aggregate(Money.Zero, (total, row) => total + row.UnitPrice.Multiply(row.QuantityOnHand)).Amount))
            .OrderBy(warehouse => warehouse.Code, StringComparer.Ordinal)
            .ToList();

        return new InventoryValuationDto(warehouses, warehouses.Sum(w => w.TotalUnits), warehouses.Sum(w => w.TotalValue));
    }

    /// <summary>
    /// Ranks products by units shipped in the half-open period [from, to). Defaults to the last 30 days.
    /// </summary>
    public async Task<Result<TopSellingReportDto>> GetTopSellingAsync(TopSellingQuery query, CancellationToken cancellationToken = default)
    {
        var to = query.To ?? clock.UtcNow;
        var from = query.From ?? to.AddDays(-DefaultPeriodDays);
        if (from >= to)
        {
            return Error.Validation("from", "'from' must be earlier than 'to'.");
        }

        var top = Math.Clamp(query.Top ?? DefaultTop, 1, MaxTop);
        var lines = await queries.GetShippedLinesAsync(from, to, cancellationToken);
        var products = lines
            .GroupBy(line => line.ProductId)
            .Select(group => new TopSellingProductDto(
                group.Key,
                group.First().Sku,
                group.First().Name,
                group.Sum(line => line.Quantity),
                group.Aggregate(Money.Zero, (total, line) => total + line.UnitPrice.Multiply(line.Quantity)).Amount))
            .OrderByDescending(product => product.QuantitySold)
            .ThenByDescending(product => product.Revenue)
            .ThenBy(product => product.Sku, StringComparer.Ordinal)
            .Take(top)
            .ToList();

        return new TopSellingReportDto(from, to, products);
    }
}
