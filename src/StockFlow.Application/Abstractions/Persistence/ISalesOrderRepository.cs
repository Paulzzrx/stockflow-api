using StockFlow.Application.Common;
using StockFlow.Domain.Orders;

namespace StockFlow.Application.Abstractions.Persistence;

public interface ISalesOrderRepository : IRepository<SalesOrder>
{
    Task<PagedResult<SalesOrder>> ListAsync(
        SalesOrderStatus? status, int page, int pageSize, CancellationToken cancellationToken = default);
}
