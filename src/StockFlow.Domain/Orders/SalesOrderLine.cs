using StockFlow.Domain.Common;

namespace StockFlow.Domain.Orders;

public sealed class SalesOrderLine : Entity
{
    internal SalesOrderLine(Guid salesOrderId, Guid productId, string productSku, string productName, Money unitPrice, int quantity)
    {
        SalesOrderId = salesOrderId;
        ProductId = Guard.NotEmpty(productId, nameof(ProductId));
        ProductSku = Guard.Required(productSku, nameof(ProductSku), Products.Sku.MaxLength);
        ProductName = Guard.Required(productName, nameof(ProductName), Products.Product.NameMaxLength);
        UnitPrice = unitPrice;
        Quantity = Guard.Positive(quantity, nameof(Quantity));
    }

    private SalesOrderLine()
    {
    }

    public Guid SalesOrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductSku { get; private set; } = string.Empty;

    public string ProductName { get; private set; } = string.Empty;

    /// <summary>
    /// Price captured when the line was added, so later catalog changes do not alter the order.
    /// </summary>
    public Money UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public Money LineTotal => UnitPrice.Multiply(Quantity);

    internal void IncreaseQuantity(int quantity) => Quantity += Guard.Positive(quantity, nameof(Quantity));
}
