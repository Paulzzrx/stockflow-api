using StockFlow.Application.Common;
using StockFlow.Application.Features.Products;
using StockFlow.Domain.Products;

namespace StockFlow.Application.Abstractions.Persistence;

public interface IProductRepository : IRepository<Product>
{
    Task<PagedResult<Product>> SearchAsync(ProductSearchCriteria criteria, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<string>> GetExistingSkusAsync(IReadOnlyCollection<string> skus, CancellationToken cancellationToken = default);
}
