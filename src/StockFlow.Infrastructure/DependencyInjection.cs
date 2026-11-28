using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StockFlow.Application.Abstractions;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Infrastructure.Persistence;
using StockFlow.Infrastructure.Persistence.Interceptors;
using StockFlow.Infrastructure.Persistence.Repositories;
using StockFlow.Infrastructure.Persistence.Seeding;
using StockFlow.Infrastructure.Security;
using StockFlow.Infrastructure.Time;

namespace StockFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();

        AddPersistence(services, configuration);
        AddSecurity(services, configuration);

        services.AddHealthChecks().AddDbContextCheck<StockFlowDbContext>("database");

        return services;
    }

    private static void AddPersistence(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>().Bind(configuration.GetSection(DatabaseOptions.SectionName));
        services.AddOptions<DemoSeedOptions>().Bind(configuration.GetSection(DemoSeedOptions.SectionName));

        services.AddScoped<AuditingInterceptor>();

        services.AddDbContext<SqliteStockFlowDbContext>((provider, options) => options
            .UseSqlite(GetConnectionString(provider, DatabaseProvider.Sqlite))
            .AddInterceptors(provider.GetRequiredService<AuditingInterceptor>()));

        services.AddDbContext<SqlServerStockFlowDbContext>((provider, options) => options
            .UseSqlServer(GetConnectionString(provider, DatabaseProvider.SqlServer), sql => sql.EnableRetryOnFailure())
            .AddInterceptors(provider.GetRequiredService<AuditingInterceptor>()));

        services.AddScoped<StockFlowDbContext>(provider =>
            provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Provider == DatabaseProvider.SqlServer
                ? provider.GetRequiredService<SqlServerStockFlowDbContext>()
                : provider.GetRequiredService<SqliteStockFlowDbContext>());

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<StockFlowDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IWarehouseRepository, WarehouseRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<ISalesOrderRepository, SalesOrderRepository>();
        services.AddScoped<IReportQueries, ReportQueries>();
        services.AddScoped<DemoDataSeeder>();
    }

    private static void AddSecurity(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IPostConfigureOptions<JwtOptions>, DevelopmentSigningKeySetup>();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();

        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.ConfigureOptions<JwtBearerOptionsSetup>();
    }

    private static string GetConnectionString(IServiceProvider provider, DatabaseProvider databaseProvider)
    {
        var name = databaseProvider.ToString();
        return provider.GetRequiredService<IConfiguration>().GetConnectionString(name)
            ?? throw new InvalidOperationException($"Connection string '{name}' is not configured.");
    }
}
