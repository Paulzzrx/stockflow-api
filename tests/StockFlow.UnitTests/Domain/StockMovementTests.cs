using StockFlow.Domain.Common;
using StockFlow.Domain.Inventory;

namespace StockFlow.UnitTests.Domain;

public class StockMovementTests
{
    private static readonly DateTime Now = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Adjustment_must_change_the_quantity() =>
        Should.Throw<InvalidDomainValueException>(() =>
            StockMovement.Adjustment(Guid.NewGuid(), Guid.NewGuid(), 0, "Count", Guid.NewGuid(), Now));

    [Fact]
    public void Transfer_requires_different_warehouses()
    {
        var warehouse = Guid.NewGuid();

        Should.Throw<InvalidDomainValueException>(() =>
            StockMovement.Transfer(Guid.NewGuid(), warehouse, warehouse, 1, "Rebalance", Guid.NewGuid(), Now));
    }

    [Fact]
    public void Every_movement_requires_a_reason() =>
        Should.Throw<InvalidDomainValueException>(() =>
            StockMovement.Receipt(Guid.NewGuid(), Guid.NewGuid(), 1, " ", null, Guid.NewGuid(), Now));

    [Fact]
    public void Receipt_records_who_and_when()
    {
        var user = Guid.NewGuid();

        var movement = StockMovement.Receipt(Guid.NewGuid(), Guid.NewGuid(), 5, "Delivery", "PO-1", user, Now);

        movement.Type.ShouldBe(StockMovementType.Receipt);
        movement.PerformedBy.ShouldBe(user);
        movement.OccurredAt.ShouldBe(Now);
        movement.Quantity.ShouldBe(5);
    }
}
