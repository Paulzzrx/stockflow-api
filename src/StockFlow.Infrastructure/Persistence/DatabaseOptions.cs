namespace StockFlow.Infrastructure.Persistence;

public enum DatabaseProvider
{
    Sqlite,
    SqlServer,
}

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Sqlite;

    /// <summary>
    /// Applies pending migrations (and the optional demo seed) when the application starts.
    /// </summary>
    public bool ApplyMigrationsOnStartup { get; set; }
}
