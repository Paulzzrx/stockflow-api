using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Features.Categories;

namespace StockFlow.Api.Endpoints;

internal static class CategoryEndpoints
{
    public static void MapCategoryEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/categories").WithTags("Categories").RequireAuthorization(Policies.CanRead);

        group.MapGet("/", async (CategoryService categories, CancellationToken ct) => TypedResults.Ok(await categories.ListAsync(ct)))
            .WithSummary("List categories.");

        group.MapGet("/{id:guid}", async (Guid id, CategoryService categories, CancellationToken ct) =>
                (await categories.GetAsync(id, ct)).ToOk())
            .WithSummary("Get a category.")
            .Produces<CategoryDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (CategoryRequest request, CategoryService categories, CancellationToken ct) =>
                (await categories.CreateAsync(request, ct)).ToCreated(c => $"{EndpointMappings.ApiPrefix}/categories/{c.Id}"))
            .WithRequestValidation<CategoryRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Create a category.")
            .Produces<CategoryDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (Guid id, CategoryRequest request, CategoryService categories, CancellationToken ct) =>
                (await categories.UpdateAsync(id, request, ct)).ToOk())
            .WithRequestValidation<CategoryRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Update a category.")
            .Produces<CategoryDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:guid}", async (Guid id, CategoryService categories, CancellationToken ct) =>
                (await categories.DeleteAsync(id, ct)).ToNoContent())
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Delete a category that no product uses.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
