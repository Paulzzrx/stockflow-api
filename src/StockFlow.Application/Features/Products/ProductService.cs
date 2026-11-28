using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Common;
using StockFlow.Domain.Products;

namespace StockFlow.Application.Features.Products;

public sealed class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    ISupplierRepository suppliers,
    IStockRepository stock,
    IUnitOfWork unitOfWork)
{
    public async Task<PagedResult<ProductDto>> SearchAsync(ProductListQuery query, CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = Paging.Normalize(query.Page, query.PageSize);
        var criteria = new ProductSearchCriteria(
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            query.CategoryId,
            query.LowStock ?? false,
            query.IsActive,
            query.SortBy ?? ProductSortField.Name,
            query.Descending ?? false,
            page,
            pageSize);

        var result = await products.SearchAsync(criteria, cancellationToken);
        return result.Map(product => product.ToDto());
    }

    public async Task<Result<ProductDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(id, cancellationToken);
        return product is null ? Error.NotFound("Product", id) : product.ToDto();
    }

    public async Task<Result<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var sku = Sku.Normalize(request.Sku);
        if (await products.ExistsAsync(p => p.Sku == sku, cancellationToken))
        {
            return Error.Conflict("product.duplicate_sku", $"A product with SKU '{sku}' already exists.");
        }

        var referenceError = await ValidateReferencesAsync(request.CategoryId, request.SupplierId, cancellationToken);
        if (referenceError is not null)
        {
            return referenceError;
        }

        var product = new Product(
            sku,
            request.Name,
            request.Description,
            request.CategoryId,
            request.SupplierId,
            Money.From(request.UnitPrice),
            request.ReorderLevel);

        products.Add(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await products.GetByIdAsync(product.Id, cancellationToken))!.ToDto();
    }

    public async Task<Result<ProductDto>> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Error.NotFound("Product", id);
        }

        if (product.Version != request.Version)
        {
            return Error.Conflict(
                "product.concurrency_conflict",
                "The product was modified by someone else. Reload it and apply your changes again.");
        }

        var referenceError = await ValidateReferencesAsync(request.CategoryId, request.SupplierId, cancellationToken);
        if (referenceError is not null)
        {
            return referenceError;
        }

        product.Update(
            request.Name,
            request.Description,
            request.CategoryId,
            request.SupplierId,
            Money.From(request.UnitPrice),
            request.ReorderLevel,
            request.IsActive);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await products.GetByIdAsync(product.Id, cancellationToken))!.ToDto();
    }

    public async Task<Result<ProductStockDto>> GetStockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Error.NotFound("Product", id);
        }

        var levels = await stock.GetLevelsByProductAsync(id, cancellationToken);
        var warehouses = levels
            .Select(level => new WarehouseStockDto(level.WarehouseId, level.QuantityOnHand, level.QuantityReserved, level.QuantityAvailable))
            .ToList();
        var totalOnHand = levels.Sum(level => level.QuantityOnHand);

        return new ProductStockDto(
            product.Id,
            product.Sku,
            product.ReorderLevel,
            totalOnHand,
            levels.Sum(level => level.QuantityReserved),
            levels.Sum(level => level.QuantityAvailable),
            totalOnHand <= product.ReorderLevel,
            warehouses);
    }

    private async Task<Error?> ValidateReferencesAsync(Guid categoryId, Guid supplierId, CancellationToken cancellationToken)
    {
        if (!await categories.ExistsAsync(c => c.Id == categoryId, cancellationToken))
        {
            return Error.Validation("categoryId", $"Category '{categoryId}' does not exist.");
        }

        if (!await suppliers.ExistsAsync(s => s.Id == supplierId, cancellationToken))
        {
            return Error.Validation("supplierId", $"Supplier '{supplierId}' does not exist.");
        }

        return null;
    }
}
