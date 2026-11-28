using StockFlow.Domain.Catalog;

namespace StockFlow.Application.Features.Suppliers;

public sealed record SupplierDto(Guid Id, string Name, string? ContactEmail, string? Phone);

public sealed record SupplierRequest(string Name, string? ContactEmail, string? Phone);

public static class SupplierMappings
{
    public static SupplierDto ToDto(this Supplier supplier) =>
        new(supplier.Id, supplier.Name, supplier.ContactEmail, supplier.Phone);
}
