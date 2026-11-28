using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Features.Stock;

namespace StockFlow.Api.Endpoints;

internal static class StockEndpoints
{
    public static void MapStockEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/stock").WithTags("Stock").RequireAuthorization(Policies.CanRead);

        group.MapGet("/movements", async ([AsParameters] StockMovementListQuery query, StockService stock, CancellationToken ct) =>
                TypedResults.Ok(await stock.ListMovementsAsync(query, ct)))
            .WithSummary("Browse the stock movement ledger.");

        group.MapPost("/receipts", async (ReceiveStockRequest request, StockService stock, CancellationToken ct) =>
                (await stock.ReceiveAsync(request, ct)).ToCreated(Location))
            .WithRequestValidation<ReceiveStockRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Receive stock into a warehouse.")
            .Produces<StockMovementDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/issues", async (IssueStockRequest request, StockService stock, CancellationToken ct) =>
                (await stock.IssueAsync(request, ct)).ToCreated(Location))
            .WithRequestValidation<IssueStockRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Issue stock out of a warehouse.")
            .Produces<StockMovementDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/adjustments", async (AdjustStockRequest request, StockService stock, CancellationToken ct) =>
                (await stock.AdjustAsync(request, ct)).ToCreated(Location))
            .WithRequestValidation<AdjustStockRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Adjust the quantity on hand, for example after a physical count.")
            .Produces<StockMovementDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/transfers", async (TransferStockRequest request, StockService stock, CancellationToken ct) =>
                (await stock.TransferAsync(request, ct)).ToCreated(Location))
            .WithRequestValidation<TransferStockRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Transfer stock between two warehouses.")
            .Produces<StockMovementDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static string Location(StockMovementDto movement) =>
        $"{EndpointMappings.ApiPrefix}/stock/movements?productId={movement.ProductId}";
}
