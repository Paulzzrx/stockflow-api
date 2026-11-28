using StockFlow.Domain.Common;

namespace StockFlow.Domain.Inventory;

public sealed class InsufficientStockException(Guid productId, Guid warehouseId, int requested, int available)
    : DomainException(
        "stock.insufficient",
        $"Insufficient stock for product '{productId}' in warehouse '{warehouseId}': requested {requested}, available {available}.")
{
    public Guid ProductId { get; } = productId;

    public Guid WarehouseId { get; } = warehouseId;

    public int Requested { get; } = requested;

    public int Available { get; } = available;
}
