namespace StockFlow.Domain.Orders;

/// <summary>
/// Allowed sales order transitions: Draft -> Confirmed -> Shipped, and Draft/Confirmed -> Cancelled.
/// Shipped and Cancelled are terminal states.
/// </summary>
public static class SalesOrderStateMachine
{
    private static readonly Dictionary<SalesOrderStatus, SalesOrderStatus[]> AllowedTransitions = new()
    {
        [SalesOrderStatus.Draft] = [SalesOrderStatus.Confirmed, SalesOrderStatus.Cancelled],
        [SalesOrderStatus.Confirmed] = [SalesOrderStatus.Shipped, SalesOrderStatus.Cancelled],
        [SalesOrderStatus.Shipped] = [],
        [SalesOrderStatus.Cancelled] = [],
    };

    public static bool CanTransition(SalesOrderStatus from, SalesOrderStatus to) =>
        AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to);

    public static void EnsureCanTransition(SalesOrderStatus from, SalesOrderStatus to)
    {
        if (!CanTransition(from, to))
        {
            throw new InvalidOrderTransitionException(from, to);
        }
    }
}
