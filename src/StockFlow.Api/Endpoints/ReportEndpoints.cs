using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Features.Reports;

namespace StockFlow.Api.Endpoints;

internal static class ReportEndpoints
{
    public static void MapReportEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/reports").WithTags("Reports").RequireAuthorization(Policies.CanRead);

        group.MapGet("/low-stock", async (ReportService reports, CancellationToken ct) =>
                TypedResults.Ok(await reports.GetLowStockAsync(ct)))
            .WithSummary("Active products whose total quantity on hand is at or below the reorder level.");

        group.MapGet("/inventory-valuation", async (ReportService reports, CancellationToken ct) =>
                TypedResults.Ok(await reports.GetInventoryValuationAsync(ct)))
            .WithSummary("Value of the stock on hand per warehouse at current unit prices.");

        group.MapGet("/top-selling", async ([AsParameters] TopSellingQuery query, ReportService reports, CancellationToken ct) =>
                (await reports.GetTopSellingAsync(query, ct)).ToOk())
            .WithSummary("Best-selling products by shipped quantity in a date range (defaults to the last 30 days).")
            .Produces<TopSellingReportDto>()
            .ProducesValidationProblem();
    }
}
