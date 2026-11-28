using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Domain.Catalog;
using StockFlow.Domain.Inventory;

namespace StockFlow.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(StockFlowDbContext context) : Repository<Category>(context), ICategoryRepository
{
    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default) =>
        await Set.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);
}

internal sealed class SupplierRepository(StockFlowDbContext context) : Repository<Supplier>(context), ISupplierRepository
{
    public async Task<IReadOnlyList<Supplier>> ListAsync(CancellationToken cancellationToken = default) =>
        await Set.AsNoTracking().OrderBy(s => s.Name).ToListAsync(cancellationToken);
}

internal sealed class WarehouseRepository(StockFlowDbContext context) : Repository<Warehouse>(context), IWarehouseRepository
{
    public async Task<IReadOnlyList<Warehouse>> ListAsync(CancellationToken cancellationToken = default) =>
        await Set.AsNoTracking().OrderBy(w => w.Code).ToListAsync(cancellationToken);
}
