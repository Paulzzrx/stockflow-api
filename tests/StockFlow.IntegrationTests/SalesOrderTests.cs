using System.Net;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Orders;
using StockFlow.Application.Features.Reports;
using StockFlow.Application.Features.Stock;
using StockFlow.Domain.Inventory;
using StockFlow.Domain.Orders;
using StockFlow.IntegrationTests.Infrastructure;

namespace StockFlow.IntegrationTests;

public class SalesOrderTests(StockFlowApiFactory factory) : IClassFixture<StockFlowApiFactory>
{
    [Fact]
    public async Task Full_lifecycle_reserves_then_issues_stock()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Lifecycle", 19.90m);
        await scenario.ReceiveAsync(product.Id, scenario.Main.Id, 10);

        var order = await CreateOrderAsync(scenario, product.Id, 4);
        order.Status.ShouldBe(SalesOrderStatus.Draft);
        order.Total.ShouldBe(79.60m);

        var confirmed = await TransitionAsync(scenario, order.Id, "confirm");
        confirmed.Status.ShouldBe(SalesOrderStatus.Confirmed);
        var reserved = await scenario.GetStockAsync(product.Id);
        (reserved.TotalOnHand, reserved.TotalReserved, reserved.TotalAvailable).ShouldBe((10, 4, 6));

        var shipped = await TransitionAsync(scenario, order.Id, "ship");
        shipped.Status.ShouldBe(SalesOrderStatus.Shipped);
        var afterShipping = await scenario.GetStockAsync(product.Id);
        (afterShipping.TotalOnHand, afterShipping.TotalReserved).ShouldBe((6, 0));

        var ledger = await (await scenario.Manager.GetAsync($"/api/v1/stock/movements?productId={product.Id}&type=Issue"))
            .ReadAsync<PagedResult<StockMovementDto>>();
        ledger.Items.ShouldHaveSingleItem().Reference.ShouldBe(order.OrderNumber);

        var topSelling = await (await scenario.Manager.GetAsync("/api/v1/reports/top-selling?top=50")).ReadAsync<TopSellingReportDto>();
        topSelling.Products.ShouldContain(p => p.ProductId == product.Id && p.QuantitySold == 4 && p.Revenue == 79.60m);
    }

    [Fact]
    public async Task Invalid_transition_returns_conflict()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Invalid");
        await scenario.ReceiveAsync(product.Id, scenario.Main.Id, 5);
        var order = await CreateOrderAsync(scenario, product.Id, 1);

        var response = await scenario.Manager.PostAsync($"/api/v1/orders/{order.Id}/ship", null);

        (await response.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("code").GetString().ShouldBe("order.invalid_transition");
    }

    [Fact]
    public async Task Cancelling_a_confirmed_order_releases_the_reservation()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Cancel");
        await scenario.ReceiveAsync(product.Id, scenario.Main.Id, 5);
        var order = await CreateOrderAsync(scenario, product.Id, 5);
        await TransitionAsync(scenario, order.Id, "confirm");

        var cancelled = await TransitionAsync(scenario, order.Id, "cancel");

        cancelled.Status.ShouldBe(SalesOrderStatus.Cancelled);
        var stock = await scenario.GetStockAsync(product.Id);
        (stock.TotalOnHand, stock.TotalReserved, stock.TotalAvailable).ShouldBe((5, 0, 5));
    }

    [Fact]
    public async Task Confirming_without_enough_stock_keeps_the_order_as_draft()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Short");
        await scenario.ReceiveAsync(product.Id, scenario.Main.Id, 2);
        var order = await CreateOrderAsync(scenario, product.Id, 3);

        var response = await scenario.Manager.PostAsync($"/api/v1/orders/{order.Id}/confirm", null);

        (await response.ReadProblemAsync(HttpStatusCode.Conflict)).GetProperty("code").GetString().ShouldBe("stock.insufficient");
        var current = await (await scenario.Manager.GetAsync($"/api/v1/orders/{order.Id}")).ReadAsync<SalesOrderDto>();
        current.Status.ShouldBe(SalesOrderStatus.Draft);
        (await scenario.GetStockAsync(product.Id)).TotalReserved.ShouldBe(0);
    }

    [Fact]
    public async Task Orders_can_be_listed_by_status()
    {
        var scenario = await InventoryScenario.CreateAsync(factory);
        var product = await scenario.CreateProductAsync("Listing");
        var order = await CreateOrderAsync(scenario, product.Id, 1);
        await TransitionAsync(scenario, order.Id, "cancel");

        var cancelled = await (await scenario.Manager.GetAsync("/api/v1/orders?status=Cancelled&pageSize=100"))
            .ReadAsync<PagedResult<SalesOrderDto>>();

        cancelled.Items.ShouldContain(o => o.Id == order.Id);
        cancelled.Items.ShouldAllBe(o => o.Status == SalesOrderStatus.Cancelled);
    }

    private static async Task<SalesOrderDto> CreateOrderAsync(InventoryScenario scenario, Guid productId, int quantity)
    {
        var request = new CreateSalesOrderRequest("ACME Ltda", scenario.Main.Id, [new SalesOrderLineRequest(productId, quantity)]);
        return await (await scenario.Manager.PostJsonAsync("/api/v1/orders", request)).ReadAsync<SalesOrderDto>(HttpStatusCode.Created);
    }

    private static async Task<SalesOrderDto> TransitionAsync(InventoryScenario scenario, Guid orderId, string action) =>
        await (await scenario.Manager.PostAsync($"/api/v1/orders/{orderId}/{action}", null)).ReadAsync<SalesOrderDto>();
}
