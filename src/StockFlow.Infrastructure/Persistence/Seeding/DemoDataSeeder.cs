using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockFlow.Application.Abstractions;
using StockFlow.Domain.Catalog;
using StockFlow.Domain.Common;
using StockFlow.Domain.Inventory;
using StockFlow.Domain.Products;
using StockFlow.Domain.Users;

namespace StockFlow.Infrastructure.Persistence.Seeding;

public sealed partial class DemoDataSeeder(
    StockFlowDbContext context,
    IPasswordHasher passwordHasher,
    IClock clock,
    IOptions<DemoSeedOptions> options,
    ILogger<DemoDataSeeder> logger)
{
    public static readonly IReadOnlyList<(string Email, string FullName, UserRole Role)> DemoUsers =
    [
        ("admin@stockflow.local", "Demo Admin", UserRole.Admin),
        ("manager@stockflow.local", "Demo Manager", UserRole.Manager),
        ("viewer@stockflow.local", "Demo Viewer", UserRole.Viewer),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(settings.Password))
        {
            LogMissingPassword(logger);
            return;
        }

        var admin = await SeedUsersAsync(settings.Password, cancellationToken);

        if (settings.IncludeSampleData && !await context.Categories.AnyAsync(cancellationToken))
        {
            SeedSampleCatalog(admin.Id);
            await context.SaveChangesAsync(cancellationToken);
            LogSampleDataSeeded(logger);
        }
    }

    private async Task<User> SeedUsersAsync(string password, CancellationToken cancellationToken)
    {
        foreach (var (email, fullName, role) in DemoUsers)
        {
            if (await context.Users.AnyAsync(u => u.Email == email, cancellationToken))
            {
                continue;
            }

            var user = new User(email, fullName, role);
            user.SetPasswordHash(passwordHasher.Hash(user, password));
            context.Users.Add(user);
            LogUserSeeded(logger, email, role);
        }

        await context.SaveChangesAsync(cancellationToken);
        return await context.Users.SingleAsync(u => u.Email == DemoUsers[0].Email, cancellationToken);
    }

    private void SeedSampleCatalog(Guid performedBy)
    {
        var electronics = new Category("Electronics", "Devices and accessories");
        var office = new Category("Office Supplies", "Paper, pens and desk items");
        var techSource = new Supplier("TechSource Distribution", "sales@techsource.example", "+55 11 4000-1000");
        var paperCo = new Supplier("PaperCo", "orders@paperco.example", null);
        var main = new Warehouse("SP-MAIN", "Sao Paulo Main", "Sao Paulo, SP");
        var campinas = new Warehouse("CPS-01", "Campinas Hub", "Campinas, SP");

        context.AddRange(electronics, office, techSource, paperCo, main, campinas);

        var products = new (Product Product, int MainStock, int HubStock)[]
        {
            (new Product("ELEC-KB-001", "Mechanical Keyboard", "ABNT2 layout, brown switches", electronics.Id, techSource.Id, Money.From(349.90m), 10), 25, 5),
            (new Product("ELEC-MS-002", "Wireless Mouse", "2.4 GHz, 1600 DPI", electronics.Id, techSource.Id, Money.From(89.90m), 15), 40, 12),
            (new Product("ELEC-MN-003", "27-inch Monitor", "QHD IPS panel", electronics.Id, techSource.Id, Money.From(1899.00m), 5), 3, 0),
            (new Product("OFF-PP-001", "A4 Paper Ream", "500 sheets, 75 g/m2", office.Id, paperCo.Id, Money.From(32.50m), 50), 120, 60),
            (new Product("OFF-PN-002", "Blue Ballpoint Pen Box", "Box with 50 pens", office.Id, paperCo.Id, Money.From(45.00m), 20), 8, 4),
        };

        var now = clock.UtcNow;
        foreach (var (product, mainStock, hubStock) in products)
        {
            context.Products.Add(product);
            Receive(product, main, mainStock, performedBy, now);
            Receive(product, campinas, hubStock, performedBy, now);
        }
    }

    private void Receive(Product product, Warehouse warehouse, int quantity, Guid performedBy, DateTime now)
    {
        if (quantity == 0)
        {
            return;
        }

        var level = new StockLevel(product.Id, warehouse.Id);
        level.Increase(quantity);
        context.StockLevels.Add(level);
        context.StockMovements.Add(
            StockMovement.Receipt(product.Id, warehouse.Id, quantity, "Opening balance (demo seed)", "SEED", performedBy, now));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Demo seed is enabled but DemoSeed:Password is empty. Skipping demo users.")]
    private static partial void LogMissingPassword(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded demo user {Email} with role {Role}.")]
    private static partial void LogUserSeeded(ILogger logger, string email, UserRole role);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded sample catalog, warehouses and opening stock.")]
    private static partial void LogSampleDataSeeded(ILogger logger);
}
