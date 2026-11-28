using StockFlow.Domain.Common;

namespace StockFlow.Domain.Catalog;

public sealed class Supplier : AuditableEntity
{
    public const int NameMaxLength = 150;
    public const int EmailMaxLength = 254;
    public const int PhoneMaxLength = 30;

    public Supplier(string name, string? contactEmail, string? phone) => Update(name, contactEmail, phone);

    private Supplier()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public string? ContactEmail { get; private set; }

    public string? Phone { get; private set; }

    public void Update(string name, string? contactEmail, string? phone)
    {
        Name = Guard.Required(name, nameof(Name), NameMaxLength);
        ContactEmail = Guard.Optional(contactEmail, nameof(ContactEmail), EmailMaxLength)?.ToLowerInvariant();
        Phone = Guard.Optional(phone, nameof(Phone), PhoneMaxLength);
    }
}
