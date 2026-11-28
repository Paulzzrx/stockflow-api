using StockFlow.Domain.Orders;

namespace StockFlow.UnitTests.Domain;

public class SalesOrderStateMachineTests
{
    [Theory]
    [InlineData(SalesOrderStatus.Draft, SalesOrderStatus.Confirmed, true)]
    [InlineData(SalesOrderStatus.Draft, SalesOrderStatus.Cancelled, true)]
    [InlineData(SalesOrderStatus.Draft, SalesOrderStatus.Shipped, false)]
    [InlineData(SalesOrderStatus.Confirmed, SalesOrderStatus.Shipped, true)]
    [InlineData(SalesOrderStatus.Confirmed, SalesOrderStatus.Cancelled, true)]
    [InlineData(SalesOrderStatus.Confirmed, SalesOrderStatus.Draft, false)]
    [InlineData(SalesOrderStatus.Shipped, SalesOrderStatus.Cancelled, false)]
    [InlineData(SalesOrderStatus.Shipped, SalesOrderStatus.Confirmed, false)]
    [InlineData(SalesOrderStatus.Cancelled, SalesOrderStatus.Confirmed, false)]
    [InlineData(SalesOrderStatus.Cancelled, SalesOrderStatus.Shipped, false)]
    public void Only_documented_transitions_are_allowed(SalesOrderStatus from, SalesOrderStatus to, bool allowed) =>
        SalesOrderStateMachine.CanTransition(from, to).ShouldBe(allowed);
}
