using System.Text;
using NSubstitute;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Import;
using StockFlow.Domain.Catalog;
using StockFlow.Domain.Products;

namespace StockFlow.UnitTests.Application;

public class ProductImportServiceTests
{
    private const string Header = "sku,name,description,category,supplier,unit_price,reorder_level";

    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly ISupplierRepository _suppliers = Substitute.For<ISupplierRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ProductImportService _service;

    public ProductImportServiceTests()
    {
        _categories.ListAsync(Arg.Any<CancellationToken>()).Returns([new Category("Electronics", null)]);
        _suppliers.ListAsync(Arg.Any<CancellationToken>()).Returns([new Supplier("TechSource", null, null)]);
        _products.GetExistingSkusAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string> { "EXISTING-1" });
        _service = new ProductImportService(_products, _categories, _suppliers, _unitOfWork);
    }

    [Fact]
    public async Task Imports_valid_rows_and_reports_invalid_ones_without_aborting()
    {
        var report = await ImportAsync(
            Header,
            "NEW-001,Keyboard,,electronics,TechSource,99.90,5",
            "bad sku,Mouse,,Electronics,TechSource,10.00,5",
            "NEW-002,Monitor,,Electronics,TechSource,1500.00,2");

        report.TotalRows.ShouldBe(3);
        report.ImportedCount.ShouldBe(2);
        report.FailedCount.ShouldBe(1);
        var error = report.Errors.ShouldHaveSingleItem();
        error.Line.ShouldBe(3);
        error.Field.ShouldBe("sku");
        _products.Received(2).Add(Arg.Any<Product>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reports_every_invalid_field_of_a_row()
    {
        var report = await ImportAsync(Header, "NEW-003,,,Unknown,Nobody,abc,-1");

        report.ImportedCount.ShouldBe(0);
        report.Errors.Select(e => e.Field).ShouldBe(["name", "category", "supplier", "unit_price", "reorder_level"]);
        report.Errors.ShouldAllBe(e => e.Line == 2);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rejects_skus_that_exist_or_repeat_within_the_file()
    {
        var report = await ImportAsync(
            Header,
            "EXISTING-1,Old,,Electronics,TechSource,1.00,0",
            "DUP-1,First,,Electronics,TechSource,1.00,0",
            "dup-1,Second,,Electronics,TechSource,1.00,0");

        report.ImportedCount.ShouldBe(1);
        report.Errors.Select(e => e.Line).ShouldBe([2, 4]);
    }

    [Fact]
    public async Task Missing_required_columns_fail_the_whole_file()
    {
        var result = await _service.ImportAsync(ToStream("sku,name\nA-1,Thing"));

        result.IsSuccess.ShouldBeFalse();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
        result.Error.Message.ShouldContain("unit_price");
    }

    [Fact]
    public async Task Empty_file_is_a_validation_error()
    {
        var result = await _service.ImportAsync(ToStream(string.Empty));

        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    private async Task<ProductImportReport> ImportAsync(params string[] lines)
    {
        var result = await _service.ImportAsync(ToStream(string.Join("\n", lines)));
        result.IsSuccess.ShouldBeTrue();
        return result.Value;
    }

    private static MemoryStream ToStream(string content) => new(Encoding.UTF8.GetBytes(content));
}
