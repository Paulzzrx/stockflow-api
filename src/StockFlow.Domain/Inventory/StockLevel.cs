using StockFlow.Domain.Common;

namespace StockFlow.Domain.Inventory;

/// <summary>
/// Quantity of one product held in one warehouse. Stock can never become negative,
/// and reserved stock can never exceed the quantity on hand.
/// </summary>
public sealed class StockLevel : AuditableEntity
{
    public StockLevel(Guid productId, Guid warehouseId)
    {
        ProductId = Guard.NotEmpty(productId, nameof(ProductId));
        WarehouseId = Guard.NotEmpty(warehouseId, nameof(WarehouseId));
    }

    private StockLevel()
    {
    }

    public Guid ProductId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public int QuantityOnHand { get; private set; }

    public int QuantityReserved { get; private set; }

    public int QuantityAvailable => QuantityOnHand - QuantityReserved;

    public Guid Version { get; private set; } = Guid.NewGuid();

    public void Increase(int quantity)
    {
        QuantityOnHand += Guard.Positive(quantity, "Quantity");
        Touch();
    }

    public void Decrease(int quantity)
    {
        EnsureAvailable(Guard.Positive(quantity, "Quantity"));
        QuantityOnHand -= quantity;
        Touch();
    }

    public void Reserve(int quantity)
    {
        EnsureAvailable(Guard.Positive(quantity, "Quantity"));
        QuantityReserved += quantity;
        Touch();
    }

    public void ReleaseReservation(int quantity)
    {
        EnsureReserved(Guard.Positive(quantity, "Quantity"));
        QuantityReserved -= quantity;
        Touch();
    }

    public void ShipReserved(int quantity)
    {
        EnsureReserved(Guard.Positive(quantity, "Quantity"));
        QuantityReserved -= quantity;
        QuantityOnHand -= quantity;
        Touch();
    }

    private void EnsureAvailable(int quantity)
    {
        if (quantity > QuantityAvailable)
        {
            throw new InsufficientStockException(ProductId, WarehouseId, quantity, QuantityAvailable);
        }
    }

    private void EnsureReserved(int quantity)
    {
        if (quantity > QuantityReserved)
        {
            throw new DomainException(
                "stock.reservation_exceeded",
                $"Cannot use {quantity} reserved units when only {QuantityReserved} are reserved.");
        }
    }

    private void Touch() => Version = Guid.NewGuid();
}
