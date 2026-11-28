using NSubstitute;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Products;
using StockFlow.Domain.Products;
using StockFlow.UnitTests.Domain;

namespace StockFlow.UnitTests.Application;

public class ProductServiceTests
{
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ProductService _service;

    public ProductServiceTests() =>
        _service = new ProductService(
            _products,
            Substitute.For<ICategoryRepository>(),
            Substitute.For<ISupplierRepository>(),
            Substitute.For<IStockRepository>(),
            _unitOfWork);

    [Fact]
    public async Task Update_with_a_stale_version_is_a_conflict()
    {
        var product = ProductTests.CreateProduct();
        _products.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        var request = new UpdateProductRequest("New name", null, product.CategoryId, product.SupplierId, 1m, 1, true, Guid.NewGuid());

        var result = await _service.UpdateAsync(product.Id, request);

        result.Error!.Code.ShouldBe("product.concurrency_conflict");
        product.Name.ShouldBe("Test product");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_clamps_paging_values()
    {
        _products.SearchAsync(Arg.Any<ProductSearchCriteria>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var criteria = call.Arg<ProductSearchCriteria>();
                return new PagedResult<Product>([], criteria.Page, criteria.PageSize, 0);
            });

        var result = await _service.SearchAsync(new ProductListQuery(Page: -3, PageSize: 1000));

        result.Page.ShouldBe(1);
        result.PageSize.ShouldBe(Paging.MaxPageSize);
    }
}
