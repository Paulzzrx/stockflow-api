using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Features.Warehouses;

namespace StockFlow.Api.Endpoints;

internal static class WarehouseEndpoints
{
    public static void MapWarehouseEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/warehouses").WithTags("Warehouses").RequireAuthorization(Policies.CanRead);

        group.MapGet("/", async (WarehouseService warehouses, CancellationToken ct) => TypedResults.Ok(await warehouses.ListAsync(ct)))
            .WithSummary("List warehouses.");

        group.MapGet("/{id:guid}", async (Guid id, WarehouseService warehouses, CancellationToken ct) =>
                (await warehouses.GetAsync(id, ct)).ToOk())
            .WithSummary("Get a warehouse.")
            .Produces<WarehouseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (CreateWarehouseRequest request, WarehouseService warehouses, CancellationToken ct) =>
                (await warehouses.CreateAsync(request, ct)).ToCreated(w => $"{EndpointMappings.ApiPrefix}/warehouses/{w.Id}"))
            .WithRequestValidation<CreateWarehouseRequest>()
            .RequireAuthorization(Policies.AdminOnly)
            .WithSummary("Create a warehouse.")
            .Produces<WarehouseDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (Guid id, UpdateWarehouseRequest request, WarehouseService warehouses, CancellationToken ct) =>
                (await warehouses.UpdateAsync(id, request, ct)).ToOk())
            .WithRequestValidation<UpdateWarehouseRequest>()
            .RequireAuthorization(Policies.AdminOnly)
            .WithSummary("Update a warehouse.")
            .Produces<WarehouseDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
