using Microsoft.EntityFrameworkCore;

namespace StockFlow.Infrastructure.Persistence;

public sealed class SqliteStockFlowDbContext(DbContextOptions<SqliteStockFlowDbContext> options)
    : StockFlowDbContext(options);

public sealed class SqlServerStockFlowDbContext(DbContextOptions<SqlServerStockFlowDbContext> options)
    : StockFlowDbContext(options);
