using StockFlow.Domain.Common;

namespace StockFlow.Domain.Catalog;

public sealed class Category : AuditableEntity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    public Category(string name, string? description) => Update(name, description);

    private Category()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public void Update(string name, string? description)
    {
        Name = Guard.Required(name, nameof(Name), NameMaxLength);
        Description = Guard.Optional(description, nameof(Description), DescriptionMaxLength);
    }
}
