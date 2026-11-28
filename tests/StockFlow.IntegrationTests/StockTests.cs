using System.Net;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Reports;
using StockFlow.Application.Features.Stock;
using StockFlow.Domain.Inventory;
using StockFlow.IntegrationTests.Infrastructure;

namespace StockFlow.IntegrationTests;

public class StockTests(StockFlowApiFactory factory) : IClassFixture<StockFlowApiFactory>
{
    [Fact]
    public async Task Receipt_and_issue_update_levels_and_ledger()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Ledger");

        await scenario.ReceiveAsync(product.Id, scenario.Main.Id, 10);
        var issue = await (await scenario.Manager.PostJsonAsync(
                "/api/v1/stock/issues", new IssueStockRequest(product.Id, scenario.Main.Id, 4, "Internal use", "REQ-1")))
            .ReadAsync<StockMovementDto>(HttpStatusCode.Created);

        issue.Type.ShouldBe(StockMovementType.Issue);
        (await scenario.GetStockAsync(product.Id)).TotalOnHand.ShouldBe(6);

        var ledger = await (await scenario.Manager.GetAsync($"/api/v1/stock/movements?productId={product.Id}"))
            .ReadAsync<PagedResult<StockMovementDto>>();
        ledger.Items.Select(m => m.Type).ShouldBe([StockMovementType.Issue, StockMovementType.Receipt], ignoreOrder: true);
        ledger.Items.ShouldAllBe(m => m.PerformedBy != Guid.Empty && m.Reason.Length > 0);
    }

    [Fact]
    public async Task Stock_never_goes_negative()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Scarce");
        await scenario.ReceiveAsync(product.Id, scenario.Main.Id, 2);

        var issue = await scenario.Manager.PostJsonAsync(
            "/api/v1/stock/issues", new IssueStockRequest(product.Id, scenario.Main.Id, 3, "Too many", null));
        var adjustment = await scenario.Manager.PostJsonAsync(
            "/api/v1/stock/adjustments", new AdjustStockRequest(product.Id, scenario.Main.Id, -5, "Count"));

        (await issue.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("code").GetString().ShouldBe("stock.insufficient");
        await adjustment.ShouldHaveStatusAsync(HttpStatusCode.Conflict);
        (await scenario.GetStockAsync(product.Id)).TotalOnHand.ShouldBe(2);
    }

    [Fact]
    public async Task Transfer_moves_stock_between_warehouses()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Mover");
        await scenario.ReceiveAsync(product.Id, scenario.Main.Id, 10);

        await (await scenario.Manager.PostJsonAsync(
                "/api/v1/stock/transfers", new TransferStockRequest(product.Id, scenario.Main.Id, scenario.Secondary.Id, 3, "Rebalance")))
            .ShouldHaveStatusAsync(HttpStatusCode.Created);

        var stock = await scenario.GetStockAsync(product.Id);
        stock.TotalOnHand.ShouldBe(10);
        stock.Warehouses.Single(w => w.WarehouseId == scenario.Main.Id).QuantityOnHand.ShouldBe(7);
        stock.Warehouses.Single(w => w.WarehouseId == scenario.Secondary.Id).QuantityOnHand.ShouldBe(3);
    }

    [Fact]
    public async Task Receipt_into_unknown_warehouse_returns_not_found()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Lost");

        var response = await scenario.Manager.PostJsonAsync(
            "/api/v1/stock/receipts", new ReceiveStockRequest(product.Id, Guid.NewGuid(), 1, "Delivery", null));

        await response.ReadProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Reports_include_low_stock_and_valuation()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var low = await scenario.CreateProductAsync("Reportlow", 2.50m, reorderLevel: 10);
        await scenario.ReceiveAsync(low.Id, scenario.Main.Id, 4);

        var lowStock = await (await scenario.Manager.GetAsync("/api/v1/reports/low-stock")).ReadAsync<List<LowStockItemDto>>();
        var valuation = await (await scenario.Manager.GetAsync("/api/v1/reports/inventory-valuation")).ReadAsync<InventoryValuationDto>();

        lowStock.ShouldContain(item => item.ProductId == low.Id && item.QuantityOnHand == 4);
        valuation.Warehouses.Single(w => w.WarehouseId == scenario.Main.Id).TotalValue.ShouldBe(10.00m);
    }
}
