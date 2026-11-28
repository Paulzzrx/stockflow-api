using StockFlow.Domain.Common;
using StockFlow.Domain.Orders;

namespace StockFlow.UnitTests.Domain;

public class SalesOrderTests
{
    private static readonly DateTime Now = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void New_order_starts_as_draft()
    {
        var order = CreateOrder();

        order.Status.ShouldBe(SalesOrderStatus.Draft);
        order.Total.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Total_is_the_sum_of_line_totals()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), "SKU-A", "A", Money.From(19.90m), 3);
        order.AddLine(Guid.NewGuid(), "SKU-B", "B", Money.From(5.05m), 2);

        order.Total.ShouldBe(Money.From(69.80m));
    }

    [Fact]
    public void Adding_the_same_product_twice_merges_the_lines()
    {
        var order = CreateOrder();
        var productId = Guid.NewGuid();

        order.AddLine(productId, "SKU-A", "A", Money.From(2m), 1);
        order.AddLine(productId, "SKU-A", "A", Money.From(2m), 4);

        order.Lines.ShouldHaveSingleItem().Quantity.ShouldBe(5);
    }

    [Fact]
    public void Empty_order_cannot_be_confirmed()
    {
        var order = CreateOrder();

        Should.Throw<DomainException>(() => order.Confirm(Now)).Code.ShouldBe("order.empty");
        order.Status.ShouldBe(SalesOrderStatus.Draft);
    }

    [Fact]
    public void Happy_path_moves_from_draft_to_shipped()
    {
        var order = CreateOrderWithLine();

        order.Confirm(Now);
        order.Ship(Now.AddHours(1));

        order.Status.ShouldBe(SalesOrderStatus.Shipped);
        order.ConfirmedAt.ShouldBe(Now);
        order.ShippedAt.ShouldBe(Now.AddHours(1));
    }

    [Fact]
    public void Lines_cannot_change_after_confirmation()
    {
        var order = CreateOrderWithLine();
        order.Confirm(Now);

        Should.Throw<DomainException>(() => order.AddLine(Guid.NewGuid(), "SKU-X", "X", Money.From(1m), 1));
    }

    [Fact]
    public void Draft_cannot_be_shipped() =>
        Should.Throw<InvalidOrderTransitionException>(() => CreateOrderWithLine().Ship(Now));

    [Fact]
    public void Shipped_order_cannot_be_cancelled()
    {
        var order = CreateOrderWithLine();
        order.Confirm(Now);
        order.Ship(Now);

        var exception = Should.Throw<InvalidOrderTransitionException>(() => order.Cancel(Now));

        exception.From.ShouldBe(SalesOrderStatus.Shipped);
        exception.To.ShouldBe(SalesOrderStatus.Cancelled);
    }

    [Fact]
    public void Cancelled_order_cannot_be_confirmed()
    {
        var order = CreateOrderWithLine();
        order.Cancel(Now);

        Should.Throw<InvalidOrderTransitionException>(() => order.Confirm(Now));
    }

    [Fact]
    public void Cancelling_a_confirmed_order_reports_a_reservation_to_release()
    {
        var order = CreateOrderWithLine();
        order.Confirm(Now);

        order.Cancel(Now).ShouldBeTrue();
        order.Status.ShouldBe(SalesOrderStatus.Cancelled);
    }

    [Fact]
    public void Cancelling_a_draft_has_no_reservation_to_release() =>
        CreateOrderWithLine().Cancel(Now).ShouldBeFalse();

    private static SalesOrder CreateOrder() => new("SO-TEST-1", "ACME", Guid.NewGuid());

    private static SalesOrder CreateOrderWithLine()
    {
        var order = CreateOrder();
        order.AddLine(Guid.NewGuid(), "SKU-A", "A", Money.From(10m), 2);
        return order;
    }
}
