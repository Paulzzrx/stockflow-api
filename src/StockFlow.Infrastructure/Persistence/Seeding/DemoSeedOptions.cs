namespace StockFlow.Infrastructure.Persistence.Seeding;

/// <summary>
/// Development-only demo data. The password is a public demo value shared by the demo accounts;
/// it must never be enabled in production.
/// </summary>
public sealed class DemoSeedOptions
{
    public const string SectionName = "DemoSeed";

    public bool Enabled { get; set; }

    public bool IncludeSampleData { get; set; }

    public string? Password { get; set; }
}
