using StockFlow.Domain.Common;

namespace StockFlow.Domain.Inventory;

public sealed class Warehouse : AuditableEntity
{
    public const int CodeMaxLength = 16;
    public const int NameMaxLength = 100;
    public const int LocationMaxLength = 200;

    public Warehouse(string code, string name, string? location)
    {
        Code = Guard.Required(code, nameof(Code), CodeMaxLength).ToUpperInvariant();
        Update(name, location);
    }

    private Warehouse()
    {
    }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string? Location { get; private set; }

    public void Update(string name, string? location)
    {
        Name = Guard.Required(name, nameof(Name), NameMaxLength);
        Location = Guard.Optional(location, nameof(Location), LocationMaxLength);
    }
}
