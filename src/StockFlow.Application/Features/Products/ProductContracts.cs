using StockFlow.Domain.Products;

namespace StockFlow.Application.Features.Products;

public sealed record ProductDto(
    Guid Id,
    string Sku,
    string Name,
    string? Description,
    Guid CategoryId,
    string? CategoryName,
    Guid SupplierId,
    string? SupplierName,
    decimal UnitPrice,
    int ReorderLevel,
    bool IsActive,
    Guid Version,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CreateProductRequest(
    string Sku,
    string Name,
    string? Description,
    Guid CategoryId,
    Guid SupplierId,
    decimal UnitPrice,
    int ReorderLevel);

/// <summary>
/// Full update of a product. <see cref="Version"/> must match the current version, otherwise the update is rejected.
/// </summary>
public sealed record UpdateProductRequest(
    string Name,
    string? Description,
    Guid CategoryId,
    Guid SupplierId,
    decimal UnitPrice,
    int ReorderLevel,
    bool IsActive,
    Guid Version);

public enum ProductSortField
{
    Name,
    Sku,
    UnitPrice,
    CreatedAt,
}

public sealed record ProductListQuery(
    string? Search = null,
    Guid? CategoryId = null,
    bool? LowStock = null,
    bool? IsActive = null,
    ProductSortField? SortBy = null,
    bool? Descending = null,
    int? Page = null,
    int? PageSize = null);

public sealed record ProductSearchCriteria(
    string? Search,
    Guid? CategoryId,
    bool LowStockOnly,
    bool? IsActive,
    ProductSortField SortBy,
    bool Descending,
    int Page,
    int PageSize);

public sealed record WarehouseStockDto(Guid WarehouseId, int QuantityOnHand, int QuantityReserved, int QuantityAvailable);

public sealed record ProductStockDto(
    Guid ProductId,
    string Sku,
    int ReorderLevel,
    int TotalOnHand,
    int TotalReserved,
    int TotalAvailable,
    bool IsLowStock,
    IReadOnlyList<WarehouseStockDto> Warehouses);

public static class ProductMappings
{
    public static ProductDto ToDto(this Product product) =>
        new(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.CategoryId,
            product.Category?.Name,
            product.SupplierId,
            product.Supplier?.Name,
            product.UnitPrice.Amount,
            product.ReorderLevel,
            product.IsActive,
            product.Version,
            product.CreatedAt,
            product.UpdatedAt);
}
