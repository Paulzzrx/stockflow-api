namespace StockFlow.Api.Endpoints;

public static class EndpointMappings
{
    public const string ApiPrefix = "/api/v1";

    public static IEndpointRouteBuilder MapStockFlowEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup(ApiPrefix);

        api.MapAuthEndpoints();
        api.MapUserEndpoints();
        api.MapCategoryEndpoints();
        api.MapSupplierEndpoints();
        api.MapWarehouseEndpoints();
        api.MapProductEndpoints();
        api.MapStockEndpoints();
        api.MapSalesOrderEndpoints();
        api.MapReportEndpoints();

        return app;
    }
}
