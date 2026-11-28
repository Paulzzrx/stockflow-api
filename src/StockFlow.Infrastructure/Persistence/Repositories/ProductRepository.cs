using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Products;
using StockFlow.Domain.Products;

namespace StockFlow.Infrastructure.Persistence.Repositories;

internal sealed class ProductRepository(StockFlowDbContext context) : Repository<Product>(context), IProductRepository
{
    private const string LikeEscape = "\\";

    protected override IQueryable<Product> Query => Set.Include(p => p.Category).Include(p => p.Supplier);

    public Task<PagedResult<Product>> SearchAsync(ProductSearchCriteria criteria, CancellationToken cancellationToken = default)
    {
        var query = Query.AsNoTracking();

        if (criteria.Search is not null)
        {
            var pattern = criteria.Search.ToContainsPattern();
            query = query.Where(p => EF.Functions.Like(p.Name, pattern, LikeEscape) || EF.Functions.Like(p.Sku, pattern, LikeEscape));
        }

        if (criteria.CategoryId is { } categoryId)
        {
            query = query.Where(p => p.CategoryId == categoryId);
        }

        if (criteria.IsActive is { } isActive)
        {
            query = query.Where(p => p.IsActive == isActive);
        }

        if (criteria.LowStockOnly)
        {
            query = query.Where(p =>
                (Context.StockLevels.Where(s => s.ProductId == p.Id).Sum(s => (int?)s.QuantityOnHand) ?? 0) <= p.ReorderLevel);
        }

        return Sort(query, criteria.SortBy, criteria.Descending)
            .ToPagedResultAsync(criteria.Page, criteria.PageSize, cancellationToken);
    }

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        await Set.Where(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<string>> GetExistingSkusAsync(
        IReadOnlyCollection<string> skus, CancellationToken cancellationToken = default)
    {
        var existing = await Set.Where(p => skus.Contains(p.Sku)).Select(p => p.Sku).ToListAsync(cancellationToken);
        return existing.ToHashSet(StringComparer.Ordinal);
    }

    private static IQueryable<Product> Sort(IQueryable<Product> query, ProductSortField sortBy, bool descending)
    {
        var sorted = sortBy switch
        {
            ProductSortField.Sku => descending ? query.OrderByDescending(p => p.Sku) : query.OrderBy(p => p.Sku),
            ProductSortField.UnitPrice => descending ? query.OrderByDescending(p => p.UnitPrice) : query.OrderBy(p => p.UnitPrice),
            ProductSortField.CreatedAt => descending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => descending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
        };

        return sorted.ThenBy(p => p.Id);
    }
}
