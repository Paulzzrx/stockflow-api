using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Import;
using StockFlow.Application.Features.Products;

namespace StockFlow.Api.Endpoints;

internal static class ProductEndpoints
{
    private const long MaxImportFileBytes = 2 * 1024 * 1024;

    public static void MapProductEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/products").WithTags("Products").RequireAuthorization(Policies.CanRead);

        group.MapGet("/", async ([AsParameters] ProductListQuery query, ProductService products, CancellationToken ct) =>
                TypedResults.Ok(await products.SearchAsync(query, ct)))
            .WithSummary("Search products with paging, filtering and sorting.");

        group.MapGet("/{id:guid}", async (Guid id, ProductService products, CancellationToken ct) =>
                (await products.GetAsync(id, ct)).ToOk())
            .WithSummary("Get a product.")
            .Produces<ProductDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/stock", async (Guid id, ProductService products, CancellationToken ct) =>
                (await products.GetStockAsync(id, ct)).ToOk())
            .WithSummary("Get stock levels of a product in every warehouse.")
            .Produces<ProductStockDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (CreateProductRequest request, ProductService products, CancellationToken ct) =>
                (await products.CreateAsync(request, ct)).ToCreated(p => $"{EndpointMappings.ApiPrefix}/products/{p.Id}"))
            .WithRequestValidation<CreateProductRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Create a product.")
            .Produces<ProductDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:guid}", async (Guid id, UpdateProductRequest request, ProductService products, CancellationToken ct) =>
                (await products.UpdateAsync(id, request, ct)).ToOk())
            .WithRequestValidation<UpdateProductRequest>()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Update a product. The request must carry the current version (optimistic concurrency).")
            .Produces<ProductDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/import", async (IFormFile file, ProductImportService importer, CancellationToken ct) =>
            {
                if (file.Length == 0 || file.Length > MaxImportFileBytes)
                {
                    return Error.Validation("file", $"The file must be between 1 byte and {MaxImportFileBytes / 1024 / 1024} MB.").ToProblem();
                }

                await using var stream = file.OpenReadStream();
                return (await importer.ImportAsync(stream, ct)).ToOk();
            })
            .DisableAntiforgery()
            .RequireAuthorization(Policies.CanManageInventory)
            .WithSummary("Import products from a CSV file and get a row-level validation report.")
            .Produces<ProductImportReport>()
            .ProducesValidationProblem();
    }
}
