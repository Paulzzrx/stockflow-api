using StockFlow.Domain.Common;
using StockFlow.Domain.Inventory;

namespace StockFlow.UnitTests.Domain;

public class StockLevelTests
{
    private readonly StockLevel _level = new(Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public void Increase_adds_to_quantity_on_hand()
    {
        _level.Increase(10);

        _level.QuantityOnHand.ShouldBe(10);
        _level.QuantityAvailable.ShouldBe(10);
    }

    [Fact]
    public void Decrease_beyond_available_throws_and_keeps_quantity()
    {
        _level.Increase(5);

        var exception = Should.Throw<InsufficientStockException>(() => _level.Decrease(6));

        exception.Available.ShouldBe(5);
        _level.QuantityOnHand.ShouldBe(5);
    }

    [Fact]
    public void Reserved_stock_cannot_be_issued_directly()
    {
        _level.Increase(10);
        _level.Reserve(8);

        _level.QuantityAvailable.ShouldBe(2);
        Should.Throw<InsufficientStockException>(() => _level.Decrease(3));
    }

    [Fact]
    public void Reserve_more_than_available_throws()
    {
        _level.Increase(3);

        Should.Throw<InsufficientStockException>(() => _level.Reserve(4));
        _level.QuantityReserved.ShouldBe(0);
    }

    [Fact]
    public void Ship_reserved_reduces_on_hand_and_reserved()
    {
        _level.Increase(10);
        _level.Reserve(4);

        _level.ShipReserved(4);

        _level.QuantityOnHand.ShouldBe(6);
        _level.QuantityReserved.ShouldBe(0);
    }

    [Fact]
    public void Release_more_than_reserved_throws()
    {
        _level.Increase(10);
        _level.Reserve(2);

        Should.Throw<DomainException>(() => _level.ReleaseReservation(3));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Non_positive_quantities_are_rejected(int quantity)
    {
        Should.Throw<InvalidDomainValueException>(() => _level.Increase(quantity));
        Should.Throw<InvalidDomainValueException>(() => _level.Decrease(quantity));
    }

    [Fact]
    public void Every_change_creates_a_new_version()
    {
        var before = _level.Version;

        _level.Increase(1);

        _level.Version.ShouldNotBe(before);
    }
}
