using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Features.Suppliers;

namespace StockFlow.Api.Endpoints;

internal static class SupplierEndpoints
{
    public static void MapSupplierEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/suppliers").WithTags("Suppliers").RequireAuthorization(Policies.CanRead);

        group.MapGet("/", async (SupplierService suppliers, CancellationToken ct) => TypedResults.Ok(await suppliers.ListAsync(ct)))
            .WithSummary("List suppliers.");

        group.MapGet("/{id:guid}", async (Guid id, SupplierService suppliers, CancellationToken ct) =>
                (await suppliers.GetAsync(id, ct)).ToOk())
            .WithSummary("Get a supplier.")
            .Produces<SupplierDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (SupplierRequest request, SupplierService suppliers, CancellationToken ct) =>
                (await suppliers.CreateAsync(request, ct)).ToCreated(s => $"{EndpointMappings.ApiPrefix}/suppliers/{s.Id}"))
            .WithRequestValidation<SupplierRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Create a supplier.")
            .Produces<SupplierDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (Guid id, SupplierRequest request, SupplierService suppliers, CancellationToken ct) =>
                (await suppliers.UpdateAsync(id, request, ct)).ToOk())
            .WithRequestValidation<SupplierRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Update a supplier.")
            .Produces<SupplierDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", async (Guid id, SupplierService suppliers, CancellationToken ct) =>
                (await suppliers.DeleteAsync(id, ct)).ToNoContent())
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Delete a supplier that no product references.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
