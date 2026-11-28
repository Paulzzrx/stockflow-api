using StockFlow.Application.Abstractions;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Users;
using StockFlow.Domain.Users;

namespace StockFlow.Application.Features.Auth;

public sealed class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    private static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "Invalid email or password.");

    private static readonly Error InvalidRefreshToken =
        Error.Unauthorized("auth.invalid_refresh_token", "The refresh token is invalid or has expired.");

    private static readonly Error ReusedRefreshToken =
        Error.Unauthorized("auth.refresh_token_reused", "The refresh token was already used, so every session of this user was revoked.");

    /// <summary>
    /// Self-registration always creates a Viewer. Elevated roles are granted by an Admin.
    /// </summary>
    public async Task<Result<UserDto>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = User.NormalizeEmail(request.Email);
        if (await users.GetByEmailAsync(email, cancellationToken) is not null)
        {
            return Error.Conflict("auth.email_taken", "An account with this email already exists.");
        }

        var user = new User(email, request.FullName, UserRole.Viewer);
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password));
        users.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return user.ToDto();
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);
        if (user is null || !passwordHasher.Verify(user, request.Password))
        {
            return InvalidCredentials;
        }

        var (response, _) = IssueTokens(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return response;
    }

    /// <summary>
    /// Exchanges a refresh token for a new token pair. Presenting a token that was already
    /// rotated is treated as theft: every active session of the user is revoked.
    /// </summary>
    public async Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var stored = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(request.RefreshToken), cancellationToken);
        if (stored is null)
        {
            return InvalidRefreshToken;
        }

        if (stored.IsRevoked)
        {
            await RevokeAllSessionsAsync(stored.UserId, now, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return ReusedRefreshToken;
        }

        var user = await users.GetByIdAsync(stored.UserId, cancellationToken);
        if (!stored.IsActive(now) || user is null)
        {
            return InvalidRefreshToken;
        }

        var (response, newTokenHash) = IssueTokens(user);
        stored.Revoke(now, newTokenHash);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return response;
    }

    public async Task<Result> LogoutAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var stored = await refreshTokens.GetByHashAsync(tokenService.HashRefreshToken(request.RefreshToken), cancellationToken);
        if (stored is not null && !stored.IsRevoked)
        {
            stored.Revoke(clock.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    private (AuthResponse Response, string RefreshTokenHash) IssueTokens(User user)
    {
        var accessToken = tokenService.CreateAccessToken(user);
        var refreshToken = tokenService.CreateRefreshToken();
        refreshTokens.Add(new RefreshToken(user.Id, refreshToken.TokenHash, clock.UtcNow, refreshToken.ExpiresAt));

        var response = new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAt,
            refreshToken.Token,
            refreshToken.ExpiresAt,
            user.ToDto());

        return (response, refreshToken.TokenHash);
    }

    private async Task RevokeAllSessionsAsync(Guid userId, DateTime now, CancellationToken cancellationToken)
    {
        foreach (var token in await refreshTokens.GetActiveByUserAsync(userId, now, cancellationToken))
        {
            token.Revoke(now);
        }
    }
}
