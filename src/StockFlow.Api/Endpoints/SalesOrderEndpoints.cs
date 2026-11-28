using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Features.Orders;

namespace StockFlow.Api.Endpoints;

internal static class SalesOrderEndpoints
{
    public static void MapSalesOrderEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/orders").WithTags("Sales orders").RequireAuthorization(Policies.CanRead);

        group.MapGet("/", async ([AsParameters] SalesOrderListQuery query, SalesOrderService orders, CancellationToken ct) =>
                TypedResults.Ok(await orders.ListAsync(query, ct)))
            .WithSummary("List sales orders, optionally filtered by status.");

        group.MapGet("/{id:guid}", async (Guid id, SalesOrderService orders, CancellationToken ct) =>
                (await orders.GetAsync(id, ct)).ToOk())
            .WithSummary("Get a sales order.")
            .Produces<SalesOrderDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (CreateSalesOrderRequest request, SalesOrderService orders, CancellationToken ct) =>
                (await orders.CreateAsync(request, ct)).ToCreated(o => $"{EndpointMappings.ApiPrefix}/orders/{o.Id}"))
            .WithRequestValidation<CreateSalesOrderRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Create a draft sales order.")
            .Produces<SalesOrderDto>(StatusCodes.Status201Created);

        MapTransition(group, "confirm", "Confirm a draft order and reserve its stock.", (orders, id, ct) => orders.ConfirmAsync(id, ct));
        MapTransition(group, "ship", "Ship a confirmed order and issue the reserved stock.", (orders, id, ct) => orders.ShipAsync(id, ct));
        MapTransition(group, "cancel", "Cancel an order and release any reserved stock.", (orders, id, ct) => orders.CancelAsync(id, ct));
    }

    private static void MapTransition(
        RouteGroupBuilder group,
        string action,
        string summary,
        Func<SalesOrderService, Guid, CancellationToken, Task<Application.Common.Result<SalesOrderDto>>> transition) =>
        group.MapPost($"/{{id:guid}}/{action}", async (Guid id, SalesOrderService orders, CancellationToken ct) =>
                (await transition(orders, id, ct)).ToOk())
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary(summary)
            .Produces<SalesOrderDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
}
