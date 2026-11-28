using StockFlow.Domain.Orders;

namespace StockFlow.Application.Features.Orders;

public sealed record SalesOrderLineRequest(Guid ProductId, int Quantity);

public sealed record CreateSalesOrderRequest(string CustomerName, Guid WarehouseId, IReadOnlyList<SalesOrderLineRequest> Lines);

public sealed record SalesOrderLineDto(Guid ProductId, string Sku, string ProductName, decimal UnitPrice, int Quantity, decimal LineTotal);

public sealed record SalesOrderDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    Guid WarehouseId,
    SalesOrderStatus Status,
    decimal Total,
    IReadOnlyList<SalesOrderLineDto> Lines,
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    DateTime? ShippedAt,
    DateTime? CancelledAt);

public sealed record SalesOrderListQuery(SalesOrderStatus? Status = null, int? Page = null, int? PageSize = null);

public static class SalesOrderMappings
{
    public static SalesOrderDto ToDto(this SalesOrder order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.CustomerName,
            order.WarehouseId,
            order.Status,
            order.Total.Amount,
            order.Lines
                .Select(line => new SalesOrderLineDto(
                    line.ProductId, line.ProductSku, line.ProductName, line.UnitPrice.Amount, line.Quantity, line.LineTotal.Amount))
                .ToList(),
            order.CreatedAt,
            order.ConfirmedAt,
            order.ShippedAt,
            order.CancelledAt);
}
