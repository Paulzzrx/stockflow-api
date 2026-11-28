using System.Net;
using System.Net.Http.Headers;
using System.Text;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Import;
using StockFlow.Application.Features.Products;
using StockFlow.Domain.Users;
using StockFlow.IntegrationTests.Infrastructure;

namespace StockFlow.IntegrationTests;

public class ProductImportTests(StockFlowApiFactory factory) : IClassFixture<StockFlowApiFactory>
{
    [Fact]
    public async Task Import_returns_a_row_level_report_and_keeps_valid_rows()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var s = scenario.Suffix;
        var csv = string.Join(
            "\n",
            "sku,name,description,category,supplier,unit_price,reorder_level",
            $"IMP-A-{s},Imported A {s},\"Quoted, with comma\",{scenario.Category.Name},{scenario.Supplier.Name},12.50,3",
            $"IMP-B-{s},Imported B {s},,{scenario.Category.Name},{scenario.Supplier.Name},abc,3",
            $"IMP-C-{s},Imported C {s},,Missing Category,{scenario.Supplier.Name},1.00,3",
            $"IMP-D-{s},Imported D {s},,{scenario.Category.Name},{scenario.Supplier.Name},7.00,0");

        var report = await (await scenario.Manager.PostAsync("/api/v1/products/import", CsvContent(csv)))
            .ReadAsync<ProductImportReport>();

        report.TotalRows.ShouldBe(4);
        report.ImportedCount.ShouldBe(2);
        report.FailedCount.ShouldBe(2);
        report.Errors.Select(e => (e.Line, e.Field)).ShouldBe([(3, "unit_price"), (4, "category")]);

        var imported = await (await scenario.Manager.GetAsync($"/api/v1/products?search=IMP-&categoryId={scenario.Category.Id}"))
            .ReadAsync<PagedResult<ProductDto>>();
        imported.Items.Select(p => p.Sku).ShouldBe([$"IMP-A-{s}", $"IMP-D-{s}"], ignoreOrder: true);
    }

    [Fact]
    public async Task Import_with_a_bad_header_is_rejected()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);

        var response = await scenario.Manager.PostAsync("/api/v1/products/import", CsvContent("sku,name\nX-1,Thing"));

        await response.ReadProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Viewer_cannot_import()
    {
        var viewer = await factory.CreateClientForAsync(UserRole.Viewer);

        var response = await viewer.PostAsync("/api/v1/products/import", CsvContent("sku"));

        await response.ShouldHaveStatusAsync(HttpStatusCode.Forbidden);
    }

    private static MultipartFormDataContent CsvContent(string csv)
    {
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(csv));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        return new MultipartFormDataContent { { file, "file", "products.csv" } };
    }
}
