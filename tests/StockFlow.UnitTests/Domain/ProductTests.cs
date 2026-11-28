using StockFlow.Domain.Common;
using StockFlow.Domain.Products;

namespace StockFlow.UnitTests.Domain;

public class ProductTests
{
    [Fact]
    public void Update_changes_the_concurrency_version()
    {
        var product = CreateProduct();
        var originalVersion = product.Version;

        product.Update("Renamed", null, product.CategoryId, product.SupplierId, Money.From(20m), 3, isActive: false);

        product.Version.ShouldNotBe(originalVersion);
        product.Name.ShouldBe("Renamed");
        product.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Negative_reorder_level_is_rejected() =>
        Should.Throw<InvalidDomainValueException>(() =>
            new Product("SKU-1", "Name", null, Guid.NewGuid(), Guid.NewGuid(), Money.From(1m), -1));

    internal static Product CreateProduct(string sku = "SKU-001", decimal price = 10m) =>
        new(sku, "Test product", null, Guid.NewGuid(), Guid.NewGuid(), Money.From(price), 5);
}
