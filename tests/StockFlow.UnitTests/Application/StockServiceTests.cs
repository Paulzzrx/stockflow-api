using System.Linq.Expressions;
using NSubstitute;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Stock;
using StockFlow.Domain.Inventory;
using StockFlow.Domain.Products;
using StockFlow.UnitTests.TestDoubles;

namespace StockFlow.UnitTests.Application;

public class StockServiceTests
{
    private readonly IStockRepository _stock = Substitute.For<IStockRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IWarehouseRepository _warehouses = Substitute.For<IWarehouseRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeCurrentUser _user = new();
    private readonly FakeClock _clock = new();
    private readonly StockService _service;
    private readonly Guid _productId = Guid.NewGuid();
    private readonly Guid _warehouseId = Guid.NewGuid();

    public StockServiceTests()
    {
        _products.ExistsAsync(Arg.Any<Expression<Func<Product, bool>>>(), Arg.Any<CancellationToken>()).Returns(true);
        _warehouses.ExistsAsync(Arg.Any<Expression<Func<Warehouse, bool>>>(), Arg.Any<CancellationToken>()).Returns(true);
        _service = new StockService(_stock, _products, _warehouses, _unitOfWork, _user, _clock);
    }

    [Fact]
    public async Task Receipt_creates_the_stock_level_and_appends_a_movement()
    {
        var result = await _service.ReceiveAsync(new ReceiveStockRequest(_productId, _warehouseId, 7, "Delivery", "PO-9"));

        result.Value.Type.ShouldBe(StockMovementType.Receipt);
        result.Value.PerformedBy.ShouldBe(_user.UserId!.Value);
        result.Value.OccurredAt.ShouldBe(_clock.UtcNow);
        _stock.Received(1).AddLevel(Arg.Is<StockLevel>(level => level.QuantityOnHand == 7));
        _stock.Received(1).AddMovement(Arg.Any<StockMovement>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Issue_more_than_available_throws_and_saves_nothing()
    {
        var level = new StockLevel(_productId, _warehouseId);
        level.Increase(2);
        _stock.GetLevelAsync(_productId, _warehouseId, Arg.Any<CancellationToken>()).Returns(level);

        await Should.ThrowAsync<InsufficientStockException>(() =>
            _service.IssueAsync(new IssueStockRequest(_productId, _warehouseId, 3, "Sale", null)));

        level.QuantityOnHand.ShouldBe(2);
        _stock.DidNotReceive().AddMovement(Arg.Any<StockMovement>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Transfer_moves_quantity_between_warehouses()
    {
        var destinationId = Guid.NewGuid();
        var source = new StockLevel(_productId, _warehouseId);
        source.Increase(10);
        var destination = new StockLevel(_productId, destinationId);
        _stock.GetLevelAsync(_productId, _warehouseId, Arg.Any<CancellationToken>()).Returns(source);
        _stock.GetLevelAsync(_productId, destinationId, Arg.Any<CancellationToken>()).Returns(destination);

        var result = await _service.TransferAsync(new TransferStockRequest(_productId, _warehouseId, destinationId, 4, "Rebalance"));

        result.Value.DestinationWarehouseId.ShouldBe(destinationId);
        source.QuantityOnHand.ShouldBe(6);
        destination.QuantityOnHand.ShouldBe(4);
    }

    [Fact]
    public async Task Unknown_product_returns_not_found()
    {
        _products.ExistsAsync(Arg.Any<Expression<Func<Product, bool>>>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _service.AdjustAsync(new AdjustStockRequest(_productId, _warehouseId, 5, "Count"));

        result.Error!.Type.ShouldBe(ErrorType.NotFound);
    }
}
