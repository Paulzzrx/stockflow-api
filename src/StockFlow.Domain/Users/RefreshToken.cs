using StockFlow.Domain.Common;

namespace StockFlow.Domain.Users;

/// <summary>
/// A refresh token stored only as a hash. Each use rotates it: the old token is revoked
/// and points to the hash of its replacement.
/// </summary>
public sealed class RefreshToken : Entity
{
    public RefreshToken(Guid userId, string tokenHash, DateTime createdAt, DateTime expiresAt)
    {
        UserId = Guard.NotEmpty(userId, nameof(UserId));
        TokenHash = Guard.Required(tokenHash, nameof(TokenHash), 128);
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    private RefreshToken()
    {
    }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTime CreatedAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public DateTime? RevokedAt { get; private set; }

    public string? ReplacedByTokenHash { get; private set; }

    public bool IsRevoked => RevokedAt is not null;

    public bool IsActive(DateTime now) => !IsRevoked && now < ExpiresAt;

    public void Revoke(DateTime revokedAt, string? replacedByTokenHash = null)
    {
        if (IsRevoked)
        {
            return;
        }

        RevokedAt = revokedAt;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
