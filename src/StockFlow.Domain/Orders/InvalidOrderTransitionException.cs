using StockFlow.Domain.Common;

namespace StockFlow.Domain.Orders;

public sealed class InvalidOrderTransitionException(SalesOrderStatus from, SalesOrderStatus to)
    : DomainException("order.invalid_transition", $"A sales order cannot move from {from} to {to}.")
{
    public SalesOrderStatus From { get; } = from;

    public SalesOrderStatus To { get; } = to;
}
