using StockFlow.Domain.Common;

namespace StockFlow.Application.Features.Reports;

public sealed record LowStockItemDto(
    Guid ProductId, string Sku, string Name, int ReorderLevel, int QuantityOnHand, int QuantityAvailable);

public sealed record WarehouseValuationDto(Guid WarehouseId, string Code, string Name, int TotalUnits, decimal TotalValue);

public sealed record InventoryValuationDto(IReadOnlyList<WarehouseValuationDto> Warehouses, int TotalUnits, decimal TotalValue);

public sealed record TopSellingProductDto(Guid ProductId, string Sku, string Name, int QuantitySold, decimal Revenue);

public sealed record TopSellingReportDto(DateTime From, DateTime To, IReadOnlyList<TopSellingProductDto> Products);

public sealed record TopSellingQuery(DateTime? From = null, DateTime? To = null, int? Top = null);

public sealed record StockValuationRow(Guid WarehouseId, string WarehouseCode, string WarehouseName, int QuantityOnHand, Money UnitPrice);

public sealed record ShippedLineRow(Guid ProductId, string Sku, string Name, int Quantity, Money UnitPrice);
