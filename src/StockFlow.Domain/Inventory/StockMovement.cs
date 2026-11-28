using StockFlow.Domain.Common;

namespace StockFlow.Domain.Inventory;

/// <summary>
/// An immutable ledger entry. Movements are only ever appended; corrections are made with new movements.
/// </summary>
public sealed class StockMovement : Entity
{
    public const int ReasonMaxLength = 250;
    public const int ReferenceMaxLength = 64;

    private StockMovement(
        StockMovementType type,
        Guid productId,
        Guid warehouseId,
        Guid? destinationWarehouseId,
        int quantity,
        string reason,
        string? reference,
        Guid performedBy,
        DateTime occurredAt)
    {
        Type = type;
        ProductId = Guard.NotEmpty(productId, nameof(ProductId));
        WarehouseId = Guard.NotEmpty(warehouseId, nameof(WarehouseId));
        DestinationWarehouseId = destinationWarehouseId;
        Quantity = quantity;
        Reason = Guard.Required(reason, nameof(Reason), ReasonMaxLength);
        Reference = Guard.Optional(reference, nameof(Reference), ReferenceMaxLength);
        PerformedBy = Guard.NotEmpty(performedBy, nameof(PerformedBy));
        OccurredAt = occurredAt;
    }

    private StockMovement()
    {
    }

    public StockMovementType Type { get; private set; }

    public Guid ProductId { get; private set; }

    /// <summary>
    /// The warehouse affected by the movement. For transfers this is the source warehouse.
    /// </summary>
    public Guid WarehouseId { get; private set; }

    public Guid? DestinationWarehouseId { get; private set; }

    /// <summary>
    /// Units moved. Always positive, except for adjustments where the sign gives the direction.
    /// </summary>
    public int Quantity { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public string? Reference { get; private set; }

    public Guid PerformedBy { get; private set; }

    public DateTime OccurredAt { get; private set; }

    public static StockMovement Receipt(
        Guid productId, Guid warehouseId, int quantity, string reason, string? reference, Guid performedBy, DateTime occurredAt) =>
        new(StockMovementType.Receipt, productId, warehouseId, null, Guard.Positive(quantity, nameof(Quantity)), reason, reference, performedBy, occurredAt);

    public static StockMovement Issue(
        Guid productId, Guid warehouseId, int quantity, string reason, string? reference, Guid performedBy, DateTime occurredAt) =>
        new(StockMovementType.Issue, productId, warehouseId, null, Guard.Positive(quantity, nameof(Quantity)), reason, reference, performedBy, occurredAt);

    public static StockMovement Adjustment(
        Guid productId, Guid warehouseId, int quantityChange, string reason, Guid performedBy, DateTime occurredAt)
    {
        if (quantityChange == 0)
        {
            throw new InvalidDomainValueException(nameof(Quantity), "An adjustment must change the quantity.");
        }

        return new StockMovement(StockMovementType.Adjustment, productId, warehouseId, null, quantityChange, reason, null, performedBy, occurredAt);
    }

    public static StockMovement Transfer(
        Guid productId, Guid sourceWarehouseId, Guid destinationWarehouseId, int quantity, string reason, Guid performedBy, DateTime occurredAt)
    {
        if (sourceWarehouseId == destinationWarehouseId)
        {
            throw new InvalidDomainValueException(nameof(DestinationWarehouseId), "Source and destination warehouses must be different.");
        }

        return new StockMovement(
            StockMovementType.Transfer,
            productId,
            sourceWarehouseId,
            Guard.NotEmpty(destinationWarehouseId, nameof(DestinationWarehouseId)),
            Guard.Positive(quantity, nameof(Quantity)),
            reason,
            null,
            performedBy,
            occurredAt);
    }
}
