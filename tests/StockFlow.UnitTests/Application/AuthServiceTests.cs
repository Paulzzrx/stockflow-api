using NSubstitute;
using StockFlow.Application.Abstractions;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Application.Features.Auth;
using StockFlow.Domain.Users;
using StockFlow.UnitTests.TestDoubles;

namespace StockFlow.UnitTests.Application;

public class AuthServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IRefreshTokenRepository _refreshTokens = Substitute.For<IRefreshTokenRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = new();
    private readonly AuthService _service;
    private readonly User _user = new("jane@example.com", "Jane", UserRole.Viewer);

    public AuthServiceTests()
    {
        _hasher.Hash(Arg.Any<User>(), Arg.Any<string>()).Returns("hashed");
        _tokens.CreateAccessToken(Arg.Any<User>()).Returns(new AccessToken("access", _clock.UtcNow.AddMinutes(15)));
        _tokens.CreateRefreshToken().Returns(new IssuedRefreshToken("new-refresh", "new-hash", _clock.UtcNow.AddDays(7)));
        _tokens.HashRefreshToken(Arg.Any<string>()).Returns(call => $"hash-of-{call.Arg<string>()}");
        _users.GetByIdAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_user);
        _service = new AuthService(_users, _refreshTokens, _hasher, _tokens, _unitOfWork, _clock);
    }

    [Fact]
    public async Task Register_creates_a_viewer_with_a_hashed_password()
    {
        var result = await _service.RegisterAsync(new RegisterRequest("New@Example.com", "Str0ngPass", "New User"));

        result.Value.Role.ShouldBe(UserRole.Viewer);
        result.Value.Email.ShouldBe("new@example.com");
        _users.Received(1).Add(Arg.Is<User>(u => u.PasswordHash == "hashed"));
    }

    [Fact]
    public async Task Register_with_a_taken_email_is_a_conflict()
    {
        _users.GetByEmailAsync("jane@example.com", Arg.Any<CancellationToken>()).Returns(_user);

        var result = await _service.RegisterAsync(new RegisterRequest("jane@example.com", "Str0ngPass", "Jane"));

        result.Error!.Type.ShouldBe(ErrorType.Conflict);
    }

    [Fact]
    public async Task Login_with_a_wrong_password_is_unauthorized()
    {
        _users.GetByEmailAsync("jane@example.com", Arg.Any<CancellationToken>()).Returns(_user);
        _hasher.Verify(_user, "wrong").Returns(false);

        var result = await _service.LoginAsync(new LoginRequest("jane@example.com", "wrong"));

        result.Error!.Code.ShouldBe("auth.invalid_credentials");
        _refreshTokens.DidNotReceive().Add(Arg.Any<RefreshToken>());
    }

    [Fact]
    public async Task Refresh_rotates_the_token()
    {
        var stored = new RefreshToken(_user.Id, "hash-of-old", _clock.UtcNow, _clock.UtcNow.AddDays(7));
        _refreshTokens.GetByHashAsync("hash-of-old", Arg.Any<CancellationToken>()).Returns(stored);

        var result = await _service.RefreshAsync(new RefreshTokenRequest("old"));

        result.Value.RefreshToken.ShouldBe("new-refresh");
        stored.IsRevoked.ShouldBeTrue();
        stored.ReplacedByTokenHash.ShouldBe("new-hash");
        _refreshTokens.Received(1).Add(Arg.Is<RefreshToken>(t => t.TokenHash == "new-hash"));
    }

    [Fact]
    public async Task Reusing_a_rotated_token_revokes_every_session()
    {
        var reused = new RefreshToken(_user.Id, "hash-of-old", _clock.UtcNow, _clock.UtcNow.AddDays(7));
        reused.Revoke(_clock.UtcNow, "hash-of-current");
        var current = new RefreshToken(_user.Id, "hash-of-current", _clock.UtcNow, _clock.UtcNow.AddDays(7));
        _refreshTokens.GetByHashAsync("hash-of-old", Arg.Any<CancellationToken>()).Returns(reused);
        _refreshTokens.GetActiveByUserAsync(_user.Id, _clock.UtcNow, Arg.Any<CancellationToken>()).Returns([current]);

        var result = await _service.RefreshAsync(new RefreshTokenRequest("old"));

        result.Error!.Code.ShouldBe("auth.refresh_token_reused");
        current.IsRevoked.ShouldBeTrue();
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
