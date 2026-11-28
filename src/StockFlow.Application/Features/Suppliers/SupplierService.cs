using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Catalog;

namespace StockFlow.Application.Features.Suppliers;

public sealed class SupplierService(ISupplierRepository suppliers, IProductRepository products, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<SupplierDto>> ListAsync(CancellationToken cancellationToken = default) =>
        (await suppliers.ListAsync(cancellationToken)).Select(supplier => supplier.ToDto()).ToList();

    public async Task<Result<SupplierDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var supplier = await suppliers.GetByIdAsync(id, cancellationToken);
        return supplier is null ? Error.NotFound("Supplier", id) : supplier.ToDto();
    }

    public async Task<Result<SupplierDto>> CreateAsync(SupplierRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (await suppliers.ExistsAsync(s => s.Name == name, cancellationToken))
        {
            return DuplicateName(name);
        }

        var supplier = new Supplier(name, request.ContactEmail, request.Phone);
        suppliers.Add(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return supplier.ToDto();
    }

    public async Task<Result<SupplierDto>> UpdateAsync(Guid id, SupplierRequest request, CancellationToken cancellationToken = default)
    {
        var supplier = await suppliers.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return Error.NotFound("Supplier", id);
        }

        var name = request.Name.Trim();
        if (await suppliers.ExistsAsync(s => s.Name == name && s.Id != id, cancellationToken))
        {
            return DuplicateName(name);
        }

        supplier.Update(name, request.ContactEmail, request.Phone);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return supplier.ToDto();
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var supplier = await suppliers.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return Error.NotFound("Supplier", id);
        }

        if (await products.ExistsAsync(p => p.SupplierId == id, cancellationToken))
        {
            return Error.Conflict("supplier.in_use", "The supplier cannot be deleted because products still reference it.");
        }

        suppliers.Remove(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static Error DuplicateName(string name) =>
        Error.Conflict("supplier.duplicate_name", $"A supplier named '{name}' already exists.");
}
