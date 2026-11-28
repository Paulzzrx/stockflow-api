using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Orders;

namespace StockFlow.Infrastructure.Persistence.Repositories;

internal sealed class SalesOrderRepository(StockFlowDbContext context) : Repository<SalesOrder>(context), ISalesOrderRepository
{
    protected override IQueryable<SalesOrder> Query => Set.Include(o => o.Lines);

    public Task<PagedResult<SalesOrder>> ListAsync(
        SalesOrderStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = Query.AsNoTracking();
        if (status is { } value)
        {
            query = query.Where(o => o.Status == value);
        }

        return query
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .ToPagedResultAsync(page, pageSize, cancellationToken);
    }
}
