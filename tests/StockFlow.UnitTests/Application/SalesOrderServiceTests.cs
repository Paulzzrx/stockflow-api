using System.Linq.Expressions;
using NSubstitute;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Orders;
using StockFlow.Domain.Common;
using StockFlow.Domain.Inventory;
using StockFlow.Domain.Orders;
using StockFlow.UnitTests.TestDoubles;

namespace StockFlow.UnitTests.Application;

public class SalesOrderServiceTests
{
    private readonly ISalesOrderRepository _orders = Substitute.For<ISalesOrderRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IWarehouseRepository _warehouses = Substitute.For<IWarehouseRepository>();
    private readonly IStockRepository _stock = Substitute.For<IStockRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly SalesOrderService _service;
    private readonly Guid _warehouseId = Guid.NewGuid();
    private readonly Guid _productId = Guid.NewGuid();
    private readonly SalesOrder _order;
    private readonly StockLevel _level;

    public SalesOrderServiceTests()
    {
        _service = new SalesOrderService(_orders, _products, _warehouses, _stock, _unitOfWork, new FakeCurrentUser(), new FakeClock());

        _order = new SalesOrder("SO-1", "ACME", _warehouseId);
        _order.AddLine(_productId, "SKU-1", "Product", Money.From(10m), 4);
        _orders.GetByIdAsync(_order.Id, Arg.Any<CancellationToken>()).Returns(_order);

        _level = new StockLevel(_productId, _warehouseId);
        _stock.GetLevelsAsync(_warehouseId, Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([_level]);
    }

    [Fact]
    public async Task Confirm_reserves_stock_for_every_line()
    {
        _level.Increase(10);

        var result = await _service.ConfirmAsync(_order.Id);

        result.Value.Status.ShouldBe(SalesOrderStatus.Confirmed);
        _level.QuantityReserved.ShouldBe(4);
        _level.QuantityAvailable.ShouldBe(6);
    }

    [Fact]
    public async Task Confirm_without_enough_stock_fails_and_saves_nothing()
    {
        _level.Increase(3);

        await Should.ThrowAsync<InsufficientStockException>(() => _service.ConfirmAsync(_order.Id));

        _level.QuantityReserved.ShouldBe(0);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Ship_issues_reserved_stock_and_writes_ledger_entries()
    {
        _level.Increase(10);
        await _service.ConfirmAsync(_order.Id);

        var result = await _service.ShipAsync(_order.Id);

        result.Value.Status.ShouldBe(SalesOrderStatus.Shipped);
        _level.QuantityOnHand.ShouldBe(6);
        _level.QuantityReserved.ShouldBe(0);
        _stock.Received(1).AddMovement(Arg.Is<StockMovement>(m =>
            m.Type == StockMovementType.Issue && m.Quantity == 4 && m.Reference == "SO-1"));
    }

    [Fact]
    public async Task Cancel_after_confirmation_releases_the_reservation()
    {
        _level.Increase(10);
        await _service.ConfirmAsync(_order.Id);

        await _service.CancelAsync(_order.Id);

        _level.QuantityReserved.ShouldBe(0);
        _level.QuantityOnHand.ShouldBe(10);
    }

    [Fact]
    public async Task Create_rejects_unknown_products()
    {
        _warehouses.ExistsAsync(Arg.Any<Expression<Func<Warehouse, bool>>>(), Arg.Any<CancellationToken>()).Returns(true);
        _products.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);

        var result = await _service.CreateAsync(
            new CreateSalesOrderRequest("ACME", _warehouseId, [new SalesOrderLineRequest(Guid.NewGuid(), 1)]));

        result.Error!.Type.ShouldBe(ErrorType.Validation);
        _orders.DidNotReceive().Add(Arg.Any<SalesOrder>());
    }
}
