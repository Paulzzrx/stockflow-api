using StockFlow.Domain.Common;

namespace StockFlow.Domain.Orders;

public sealed class SalesOrder : AuditableEntity
{
    public const int OrderNumberMaxLength = 32;
    public const int CustomerNameMaxLength = 200;

    private readonly List<SalesOrderLine> _lines = [];

    public SalesOrder(string orderNumber, string customerName, Guid warehouseId)
    {
        OrderNumber = Guard.Required(orderNumber, nameof(OrderNumber), OrderNumberMaxLength);
        CustomerName = Guard.Required(customerName, nameof(CustomerName), CustomerNameMaxLength);
        WarehouseId = Guard.NotEmpty(warehouseId, nameof(WarehouseId));
        Status = SalesOrderStatus.Draft;
    }

    private SalesOrder()
    {
    }

    public string OrderNumber { get; private set; } = string.Empty;

    public string CustomerName { get; private set; } = string.Empty;

    /// <summary>
    /// Warehouse that fulfils the order: stock is reserved and issued from here.
    /// </summary>
    public Guid WarehouseId { get; private set; }

    public SalesOrderStatus Status { get; private set; }

    public DateTime? ConfirmedAt { get; private set; }

    public DateTime? ShippedAt { get; private set; }

    public DateTime? CancelledAt { get; private set; }

    public IReadOnlyCollection<SalesOrderLine> Lines => _lines.AsReadOnly();

    public Money Total => _lines.Aggregate(Money.Zero, (total, line) => total + line.LineTotal);

    /// <summary>
    /// Adds a line while the order is a draft. Adding the same product twice increases the existing line.
    /// </summary>
    public void AddLine(Guid productId, string productSku, string productName, Money unitPrice, int quantity)
    {
        if (Status != SalesOrderStatus.Draft)
        {
            throw new DomainException("order.not_editable", "Lines can only be changed while the order is a draft.");
        }

        var existing = _lines.Find(line => line.ProductId == productId);
        if (existing is not null)
        {
            existing.IncreaseQuantity(quantity);
            return;
        }

        _lines.Add(new SalesOrderLine(Id, productId, productSku, productName, unitPrice, quantity));
    }

    public void Confirm(DateTime confirmedAt)
    {
        SalesOrderStateMachine.EnsureCanTransition(Status, SalesOrderStatus.Confirmed);
        if (_lines.Count == 0)
        {
            throw new DomainException("order.empty", "An order needs at least one line before it can be confirmed.");
        }

        Status = SalesOrderStatus.Confirmed;
        ConfirmedAt = confirmedAt;
    }

    public void Ship(DateTime shippedAt)
    {
        SalesOrderStateMachine.EnsureCanTransition(Status, SalesOrderStatus.Shipped);
        Status = SalesOrderStatus.Shipped;
        ShippedAt = shippedAt;
    }

    /// <summary>
    /// Cancels the order and reports whether stock had been reserved and must now be released.
    /// </summary>
    public bool Cancel(DateTime cancelledAt)
    {
        SalesOrderStateMachine.EnsureCanTransition(Status, SalesOrderStatus.Cancelled);
        var hadReservation = Status == SalesOrderStatus.Confirmed;
        Status = SalesOrderStatus.Cancelled;
        CancelledAt = cancelledAt;
        return hadReservation;
    }
}
