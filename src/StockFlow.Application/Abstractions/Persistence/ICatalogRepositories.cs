using StockFlow.Domain.Catalog;
using StockFlow.Domain.Inventory;

namespace StockFlow.Application.Abstractions.Persistence;

public interface ICategoryRepository : IRepository<Category>
{
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default);
}

public interface ISupplierRepository : IRepository<Supplier>
{
    Task<IReadOnlyList<Supplier>> ListAsync(CancellationToken cancellationToken = default);
}

public interface IWarehouseRepository : IRepository<Warehouse>
{
    Task<IReadOnlyList<Warehouse>> ListAsync(CancellationToken cancellationToken = default);
}
