using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Domain.Users;

namespace StockFlow.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(StockFlowDbContext context) : Repository<User>(context), IUserRepository
{
    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) =>
        await Set.AsNoTracking().OrderBy(u => u.Email).ToListAsync(cancellationToken);
}

internal sealed class RefreshTokenRepository(StockFlowDbContext context) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
        context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveByUserAsync(
        Guid userId, DateTime now, CancellationToken cancellationToken = default) =>
        await context.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .ToListAsync(cancellationToken);

    public void Add(RefreshToken refreshToken) => context.RefreshTokens.Add(refreshToken);
}
