using StockFlow.Domain.Inventory;

namespace StockFlow.Application.Features.Stock;

public sealed record ReceiveStockRequest(Guid ProductId, Guid WarehouseId, int Quantity, string Reason, string? Reference);

public sealed record IssueStockRequest(Guid ProductId, Guid WarehouseId, int Quantity, string Reason, string? Reference);

/// <summary>
/// Corrects the quantity on hand, for example after a physical count. A negative change removes stock.
/// </summary>
public sealed record AdjustStockRequest(Guid ProductId, Guid WarehouseId, int QuantityChange, string Reason);

public sealed record TransferStockRequest(
    Guid ProductId, Guid SourceWarehouseId, Guid DestinationWarehouseId, int Quantity, string Reason);

public sealed record StockMovementDto(
    Guid Id,
    StockMovementType Type,
    Guid ProductId,
    Guid WarehouseId,
    Guid? DestinationWarehouseId,
    int Quantity,
    string Reason,
    string? Reference,
    Guid PerformedBy,
    DateTime OccurredAt);

public sealed record StockMovementListQuery(
    Guid? ProductId = null,
    Guid? WarehouseId = null,
    StockMovementType? Type = null,
    int? Page = null,
    int? PageSize = null);

public sealed record StockMovementCriteria(
    Guid? ProductId, Guid? WarehouseId, StockMovementType? Type, int Page, int PageSize);

public static class StockMappings
{
    public static StockMovementDto ToDto(this StockMovement movement) =>
        new(
            movement.Id,
            movement.Type,
            movement.ProductId,
            movement.WarehouseId,
            movement.DestinationWarehouseId,
            movement.Quantity,
            movement.Reason,
            movement.Reference,
            movement.PerformedBy,
            movement.OccurredAt);
}
