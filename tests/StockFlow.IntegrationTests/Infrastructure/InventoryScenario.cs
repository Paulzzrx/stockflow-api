using System.Net;
using StockFlow.Application.Features.Categories;
using StockFlow.Application.Features.Products;
using StockFlow.Application.Features.Stock;
using StockFlow.Application.Features.Suppliers;
using StockFlow.Application.Features.Warehouses;
using StockFlow.Domain.Users;

namespace StockFlow.IntegrationTests.Infrastructure;

/// <summary>
/// Creates an isolated catalog (unique names) through the public API so tests can share one database.
/// </summary>
public sealed class InventoryScenario
{
    private InventoryScenario(HttpClient manager, string suffix, CategoryDto category, SupplierDto supplier, WarehouseDto main, WarehouseDto secondary)
    {
        Manager = manager;
        Suffix = suffix;
        Category = category;
        Supplier = supplier;
        Main = main;
        Secondary = secondary;
    }

    public HttpClient Manager { get; }

    public string Suffix { get; }

    public CategoryDto Category { get; }

    public SupplierDto Supplier { get; }

    public WarehouseDto Main { get; }

    public WarehouseDto Secondary { get; }

    public static async Task<InventoryScenario> CreateAsync(StockFlowApiFactory factory)
    {
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var admin = await factory.CreateClientForAsync(UserRole.Admin);
        var manager = await factory.CreateClientForAsync(UserRole.Manager);

        var category = await (await manager.PostJsonAsync("/api/v1/categories", new CategoryRequest($"Category {suffix}", null)))
            .ReadAsync<CategoryDto>(HttpStatusCode.Created);
        var supplier = await (await manager.PostJsonAsync("/api/v1/suppliers", new SupplierRequest($"Supplier {suffix}", null, null)))
            .ReadAsync<SupplierDto>(HttpStatusCode.Created);
        var main = await (await admin.PostJsonAsync("/api/v1/warehouses", new CreateWarehouseRequest($"M-{suffix}", "Main", null)))
            .ReadAsync<WarehouseDto>(HttpStatusCode.Created);
        var secondary = await (await admin.PostJsonAsync("/api/v1/warehouses", new CreateWarehouseRequest($"S-{suffix}", "Secondary", null)))
            .ReadAsync<WarehouseDto>(HttpStatusCode.Created);

        return new InventoryScenario(manager, suffix, category, supplier, main, secondary);
    }

    public async Task<ProductDto> CreateProductAsync(string name, decimal unitPrice = 10m, int reorderLevel = 5)
    {
        var sku = $"{name[..Math.Min(name.Length, 6)].ToUpperInvariant().Replace(' ', '-')}-{Suffix}";
        var request = new CreateProductRequest(sku, $"{name} {Suffix}", null, Category.Id, Supplier.Id, unitPrice, reorderLevel);
        return await (await Manager.PostJsonAsync("/api/v1/products", request)).ReadAsync<ProductDto>(HttpStatusCode.Created);
    }

    public async Task ReceiveAsync(Guid productId, Guid warehouseId, int quantity) =>
        await (await Manager.PostJsonAsync(
                "/api/v1/stock/receipts", new ReceiveStockRequest(productId, warehouseId, quantity, "Test receipt", null)))
            .ShouldHaveStatusAsync(HttpStatusCode.Created);

    public async Task<ProductStockDto> GetStockAsync(Guid productId) =>
        await (await Manager.GetAsync($"/api/v1/products/{productId}/stock")).ReadAsync<ProductStockDto>();
}
