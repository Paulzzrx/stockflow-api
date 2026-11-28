using NSubstitute;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Reports;
using StockFlow.Domain.Common;
using StockFlow.UnitTests.TestDoubles;

namespace StockFlow.UnitTests.Application;

public class ReportServiceTests
{
    private readonly IReportQueries _queries = Substitute.For<IReportQueries>();
    private readonly FakeClock _clock = new();
    private readonly ReportService _service;

    public ReportServiceTests() => _service = new ReportService(_queries, _clock);

    [Fact]
    public async Task Valuation_multiplies_quantity_by_price_per_warehouse()
    {
        var main = Guid.NewGuid();
        var hub = Guid.NewGuid();
        _queries.GetStockValuationRowsAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new StockValuationRow(main, "MAIN", "Main", 3, Money.From(10.50m)),
            new StockValuationRow(main, "MAIN", "Main", 2, Money.From(1.25m)),
            new StockValuationRow(hub, "HUB", "Hub", 10, Money.From(0.99m)),
        ]);

        var report = await _service.GetInventoryValuationAsync();

        report.Warehouses.Select(w => (w.Code, w.TotalUnits, w.TotalValue)).ShouldBe([("HUB", 10, 9.90m), ("MAIN", 5, 34.00m)]);
        report.TotalValue.ShouldBe(43.90m);
    }

    [Fact]
    public async Task Top_selling_ranks_by_quantity_and_respects_the_limit()
    {
        var keyboard = Guid.NewGuid();
        var mouse = Guid.NewGuid();
        _queries.GetShippedLinesAsync(Arg.Any<DateTime>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).Returns(
        [
            new ShippedLineRow(keyboard, "KB", "Keyboard", 2, Money.From(100m)),
            new ShippedLineRow(mouse, "MS", "Mouse", 3, Money.From(20m)),
            new ShippedLineRow(keyboard, "KB", "Keyboard", 2, Money.From(90m)),
        ]);

        var result = await _service.GetTopSellingAsync(new TopSellingQuery(Top: 1));

        var top = result.Value.Products.ShouldHaveSingleItem();
        top.Sku.ShouldBe("KB");
        top.QuantitySold.ShouldBe(4);
        top.Revenue.ShouldBe(380m);
        result.Value.To.ShouldBe(_clock.UtcNow);
    }

    [Fact]
    public async Task Top_selling_rejects_an_empty_period()
    {
        var result = await _service.GetTopSellingAsync(new TopSellingQuery(From: _clock.UtcNow, To: _clock.UtcNow));

        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }
}
