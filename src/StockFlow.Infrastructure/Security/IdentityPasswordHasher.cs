using Microsoft.AspNetCore.Identity;
using StockFlow.Application.Abstractions;
using StockFlow.Domain.Users;

namespace StockFlow.Infrastructure.Security;

/// <summary>
/// Adapts ASP.NET Core Identity's PBKDF2 password hasher to the application abstraction.
/// </summary>
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(User user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
