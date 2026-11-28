using StockFlow.Domain.Catalog;
using StockFlow.Domain.Common;

namespace StockFlow.Domain.Products;

public sealed class Product : AuditableEntity
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    public Product(
        string sku,
        string name,
        string? description,
        Guid categoryId,
        Guid supplierId,
        Money unitPrice,
        int reorderLevel)
    {
        Sku = Products.Sku.Normalize(sku);
        IsActive = true;
        Apply(name, description, categoryId, supplierId, unitPrice, reorderLevel);
    }

    private Product()
    {
    }

    public string Sku { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid CategoryId { get; private set; }

    public Category? Category { get; private set; }

    public Guid SupplierId { get; private set; }

    public Supplier? Supplier { get; private set; }

    public Money UnitPrice { get; private set; }

    public int ReorderLevel { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>
    /// Optimistic concurrency token. It changes on every update, so stale writes can be detected.
    /// </summary>
    public Guid Version { get; private set; } = Guid.NewGuid();

    public void Update(
        string name,
        string? description,
        Guid categoryId,
        Guid supplierId,
        Money unitPrice,
        int reorderLevel,
        bool isActive)
    {
        Apply(name, description, categoryId, supplierId, unitPrice, reorderLevel);
        IsActive = isActive;
        Version = Guid.NewGuid();
    }

    private void Apply(
        string name,
        string? description,
        Guid categoryId,
        Guid supplierId,
        Money unitPrice,
        int reorderLevel)
    {
        Name = Guard.Required(name, nameof(Name), NameMaxLength);
        Description = Guard.Optional(description, nameof(Description), DescriptionMaxLength);
        CategoryId = Guard.NotEmpty(categoryId, nameof(CategoryId));
        SupplierId = Guard.NotEmpty(supplierId, nameof(SupplierId));
        UnitPrice = unitPrice;
        ReorderLevel = Guard.NotNegative(reorderLevel, nameof(ReorderLevel));
    }
}
