using StockFlow.Application.Features.Auth;
using StockFlow.Application.Features.Orders;
using StockFlow.Application.Features.Products;
using StockFlow.Application.Features.Stock;

namespace StockFlow.UnitTests.Application;

public class ValidatorTests
{
    [Theory]
    [InlineData("short1A")]
    [InlineData("alllowercase1")]
    [InlineData("ALLUPPERCASE1")]
    [InlineData("NoDigitsHere")]
    public void Register_rejects_weak_passwords(string password)
    {
        var result = new RegisterRequestValidator().Validate(new RegisterRequest("jane@example.com", password, "Jane"));

        result.Errors.ShouldContain(e => e.PropertyName == nameof(RegisterRequest.Password));
    }

    [Fact]
    public void Register_accepts_a_valid_request() =>
        new RegisterRequestValidator().Validate(new RegisterRequest("jane@example.com", "Str0ngPass", "Jane")).IsValid.ShouldBeTrue();

    [Fact]
    public void Product_price_with_three_decimals_is_rejected()
    {
        var request = new CreateProductRequest("SKU-1", "Name", null, Guid.NewGuid(), Guid.NewGuid(), 1.999m, 0);

        new CreateProductRequestValidator().Validate(request)
            .Errors.ShouldContain(e => e.PropertyName == nameof(CreateProductRequest.UnitPrice));
    }

    [Fact]
    public void Product_with_invalid_sku_and_negative_values_reports_each_field()
    {
        var request = new CreateProductRequest("a b", "", null, Guid.Empty, Guid.NewGuid(), -1m, -5);

        var fields = new CreateProductRequestValidator().Validate(request).Errors.Select(e => e.PropertyName).ToHashSet();

        fields.ShouldBe(["Sku", "Name", "CategoryId", "UnitPrice", "ReorderLevel"], ignoreOrder: true);
    }

    [Fact]
    public void Transfer_to_the_same_warehouse_is_rejected()
    {
        var warehouse = Guid.NewGuid();
        var request = new TransferStockRequest(Guid.NewGuid(), warehouse, warehouse, 1, "Rebalance");

        new TransferStockRequestValidator().Validate(request)
            .Errors.ShouldContain(e => e.PropertyName == nameof(TransferStockRequest.DestinationWarehouseId));
    }

    [Fact]
    public void Order_requires_lines_with_positive_quantities()
    {
        var validator = new CreateSalesOrderRequestValidator();

        validator.Validate(new CreateSalesOrderRequest("ACME", Guid.NewGuid(), [])).IsValid.ShouldBeFalse();
        validator.Validate(new CreateSalesOrderRequest("ACME", Guid.NewGuid(), [new SalesOrderLineRequest(Guid.NewGuid(), 0)]))
            .Errors.ShouldContain(e => e.PropertyName == "Lines[0].Quantity");
    }
}
