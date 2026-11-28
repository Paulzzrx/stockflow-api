using StockFlow.Domain.Users;

namespace StockFlow.Api.Authorization;

public static class Policies
{
    public const string CanRead = nameof(CanRead);
    public const string CanManageInventory = nameof(CanManageInventory);
    public const string AdminOnly = nameof(AdminOnly);

    public static IServiceCollection AddStockFlowAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(CanRead, policy => policy.RequireRole(nameof(UserRole.Viewer), nameof(UserRole.Manager), nameof(UserRole.Admin)))
            .AddPolicy(CanManageInventory, policy => policy.RequireRole(nameof(UserRole.Manager), nameof(UserRole.Admin)))
            .AddPolicy(AdminOnly, policy => policy.RequireRole(nameof(UserRole.Admin)));

        return services;
    }
}
