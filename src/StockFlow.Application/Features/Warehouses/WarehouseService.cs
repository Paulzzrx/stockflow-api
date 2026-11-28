using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Inventory;

namespace StockFlow.Application.Features.Warehouses;

public sealed class WarehouseService(IWarehouseRepository warehouses, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<WarehouseDto>> ListAsync(CancellationToken cancellationToken = default) =>
        (await warehouses.ListAsync(cancellationToken)).Select(warehouse => warehouse.ToDto()).ToList();

    public async Task<Result<WarehouseDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await warehouses.GetByIdAsync(id, cancellationToken);
        return warehouse is null ? Error.NotFound("Warehouse", id) : warehouse.ToDto();
    }

    public async Task<Result<WarehouseDto>> CreateAsync(CreateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await warehouses.ExistsAsync(w => w.Code == code, cancellationToken))
        {
            return Error.Conflict("warehouse.duplicate_code", $"A warehouse with code '{code}' already exists.");
        }

        var warehouse = new Warehouse(code, request.Name, request.Location);
        warehouses.Add(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return warehouse.ToDto();
    }

    public async Task<Result<WarehouseDto>> UpdateAsync(Guid id, UpdateWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var warehouse = await warehouses.GetByIdAsync(id, cancellationToken);
        if (warehouse is null)
        {
            return Error.NotFound("Warehouse", id);
        }

        warehouse.Update(request.Name, request.Location);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return warehouse.ToDto();
    }
}
