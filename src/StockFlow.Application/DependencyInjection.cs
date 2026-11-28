using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using StockFlow.Application.Features.Auth;
using StockFlow.Application.Features.Categories;
using StockFlow.Application.Features.Import;
using StockFlow.Application.Features.Orders;
using StockFlow.Application.Features.Products;
using StockFlow.Application.Features.Reports;
using StockFlow.Application.Features.Stock;
using StockFlow.Application.Features.Suppliers;
using StockFlow.Application.Features.Users;
using StockFlow.Application.Features.Warehouses;

namespace StockFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<SupplierService>();
        services.AddScoped<WarehouseService>();
        services.AddScoped<ProductService>();
        services.AddScoped<ProductImportService>();
        services.AddScoped<StockService>();
        services.AddScoped<SalesOrderService>();
        services.AddScoped<ReportService>();

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Singleton);

        return services;
    }
}
