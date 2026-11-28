using StockFlow.Domain.Common;

namespace StockFlow.Domain.Users;

public sealed class User : AuditableEntity
{
    public const int EmailMaxLength = 254;
    public const int FullNameMaxLength = 150;

    public User(string email, string fullName, UserRole role)
    {
        Email = NormalizeEmail(email);
        FullName = Guard.Required(fullName, nameof(FullName), FullNameMaxLength);
        Role = role;
    }

    private User()
    {
    }

    public string Email { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public static string NormalizeEmail(string email) =>
        Guard.Required(email, nameof(Email), EmailMaxLength).ToLowerInvariant();

    public void SetPasswordHash(string passwordHash) =>
        PasswordHash = Guard.Required(passwordHash, nameof(PasswordHash), int.MaxValue);

    public void ChangeRole(UserRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new InvalidDomainValueException(nameof(Role), "Unknown role.");
        }

        Role = role;
    }
}
