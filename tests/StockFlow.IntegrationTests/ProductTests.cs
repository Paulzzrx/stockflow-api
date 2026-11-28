using System.Net;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Products;
using StockFlow.IntegrationTests.Infrastructure;

namespace StockFlow.IntegrationTests;

public class ProductTests(StockFlowApiFactory factory) : IClassFixture<StockFlowApiFactory>
{
    [Fact]
    public async Task Created_product_can_be_read_back()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);

        var created = await scenario.CreateProductAsync("Keyboard", 349.90m);
        var fetched = await (await scenario.Manager.GetAsync($"/api/v1/products/{created.Id}")).ReadAsync<ProductDto>();

        fetched.Sku.ShouldBe(created.Sku);
        fetched.UnitPrice.ShouldBe(349.90m);
        fetched.CategoryName.ShouldBe(scenario.Category.Name);
        fetched.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task Unknown_product_returns_not_found_problem()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);

        var problem = await (await scenario.Manager.GetAsync($"/api/v1/products/{Guid.NewGuid()}")).ReadProblemAsync(HttpStatusCode.NotFound);

        problem.GetProperty("code").GetString().ShouldBe("product.not_found");
    }

    [Fact]
    public async Task Duplicate_sku_returns_conflict()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var existing = await scenario.CreateProductAsync("Mouse");
        var request = new CreateProductRequest(existing.Sku.ToLowerInvariant(), "Copy", null, scenario.Category.Id, scenario.Supplier.Id, 1m, 0);

        var problem = await (await scenario.Manager.PostJsonAsync("/api/v1/products", request)).ReadProblemAsync(HttpStatusCode.Conflict);

        problem.GetProperty("code").GetString().ShouldBe("product.duplicate_sku");
    }

    [Fact]
    public async Task Invalid_product_returns_field_errors()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var request = new CreateProductRequest("no spaces allowed", "", null, scenario.Category.Id, scenario.Supplier.Id, 1.234m, -1);

        var problem = await (await scenario.Manager.PostJsonAsync("/api/v1/products", request)).ReadProblemAsync(HttpStatusCode.BadRequest);

        var errors = problem.GetProperty("errors");
        foreach (var field in new[] { "sku", "name", "unitPrice", "reorderLevel" })
        {
            errors.TryGetProperty(field, out _).ShouldBeTrue(field);
        }
    }

    [Fact]
    public async Task Unknown_category_returns_validation_problem()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var request = new CreateProductRequest($"CAT-{scenario.Suffix}", "Orphan", null, Guid.NewGuid(), scenario.Supplier.Id, 1m, 0);

        var problem = await (await scenario.Manager.PostJsonAsync("/api/v1/products", request)).ReadProblemAsync(HttpStatusCode.BadRequest);

        problem.GetProperty("errors").TryGetProperty("categoryId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Stale_version_update_returns_conflict()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Monitor", 1000m);
        UpdateProductRequest Update(string name) =>
            new(name, null, product.CategoryId, product.SupplierId, 1100m, 3, true, product.Version);

        var first = await (await scenario.Manager.PutJsonAsync($"/api/v1/products/{product.Id}", Update("First writer")))
            .ReadAsync<ProductDto>();
        var second = await scenario.Manager.PutJsonAsync($"/api/v1/products/{product.Id}", Update("Second writer"));

        first.Version.ShouldNotBe(product.Version);
        (await second.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("code").GetString().ShouldBe("product.concurrency_conflict");
        var current = await (await scenario.Manager.GetAsync($"/api/v1/products/{product.Id}")).ReadAsync<ProductDto>();
        current.Name.ShouldBe("First writer");
    }

    [Fact]
    public async Task Search_supports_filtering_sorting_and_paging()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        await scenario.CreateProductAsync("Cheap", 5m);
        await scenario.CreateProductAsync("Medium", 50m);
        var expensive = await scenario.CreateProductAsync("Pricey", 500m);

        var page = await (await scenario.Manager.GetAsync(
                $"/api/v1/products?search={scenario.Suffix}&categoryId={scenario.Category.Id}&sortBy=UnitPrice&descending=true&page=1&pageSize=2"))
            .ReadAsync<PagedResult<ProductDto>>();

        page.TotalCount.ShouldBe(3);
        page.TotalPages.ShouldBe(2);
        page.Items.Select(p => p.UnitPrice).ShouldBe([500m, 50m]);
        page.Items[0].Id.ShouldBe(expensive.Id);
    }

    [Fact]
    public async Task Low_stock_filter_returns_products_at_or_below_reorder_level()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var low = await scenario.CreateProductAsync("Lowstock", reorderLevel: 5);
        var healthy = await scenario.CreateProductAsync("Healthy", reorderLevel: 5);
        await scenario.ReceiveAsync(low.Id, scenario.Main.Id, 5);
        await scenario.ReceiveAsync(healthy.Id, scenario.Main.Id, 6);

        var page = await (await scenario.Manager.GetAsync($"/api/v1/products?search={scenario.Suffix}&lowStock=true"))
            .ReadAsync<PagedResult<ProductDto>>();

        page.Items.ShouldHaveSingleItem().Id.ShouldBe(low.Id);
    }

    [Fact]
    public async Task Category_in_use_cannot_be_deleted()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        await scenario.CreateProductAsync("Blocker");

        var response = await scenario.Manager.DeleteAsync($"/api/v1/categories/{scenario.Category.Id}");

        (await response.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("code").GetString().ShouldBe("category.in_use");
    }
}
