using StockFlow.Domain.Inventory;

namespace StockFlow.Application.Features.Warehouses;

public sealed record WarehouseDto(Guid Id, string Code, string Name, string? Location);

public sealed record CreateWarehouseRequest(string Code, string Name, string? Location);

public sealed record UpdateWarehouseRequest(string Name, string? Location);

public static class WarehouseMappings
{
    public static WarehouseDto ToDto(this Warehouse warehouse) =>
        new(warehouse.Id, warehouse.Code, warehouse.Name, warehouse.Location);
}
