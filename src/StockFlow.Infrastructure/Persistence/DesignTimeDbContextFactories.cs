using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StockFlow.Infrastructure.Persistence;

/// <summary>
/// Used only by the EF Core tools to generate migrations. No database connection is opened.
/// </summary>
public sealed class SqliteDesignTimeDbContextFactory : IDesignTimeDbContextFactory<SqliteStockFlowDbContext>
{
    public SqliteStockFlowDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SqliteStockFlowDbContext>().UseSqlite("Data Source=design-time.db").Options);
}

public sealed class SqlServerDesignTimeDbContextFactory : IDesignTimeDbContextFactory<SqlServerStockFlowDbContext>
{
    public SqlServerStockFlowDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SqlServerStockFlowDbContext>()
            .UseSqlServer("Server=localhost;Database=StockFlow;Integrated Security=true;TrustServerCertificate=true")
            .Options);
}
