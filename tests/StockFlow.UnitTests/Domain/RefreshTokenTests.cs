using StockFlow.Domain.Users;

namespace StockFlow.UnitTests.Domain;

public class RefreshTokenTests
{
    private static readonly DateTime Now = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Token_is_active_until_it_expires()
    {
        var token = new RefreshToken(Guid.NewGuid(), "hash", Now, Now.AddDays(7));

        token.IsActive(Now.AddDays(6)).ShouldBeTrue();
        token.IsActive(Now.AddDays(7)).ShouldBeFalse();
    }

    [Fact]
    public void Revoked_token_keeps_the_hash_of_its_replacement()
    {
        var token = new RefreshToken(Guid.NewGuid(), "hash", Now, Now.AddDays(7));

        token.Revoke(Now, "next-hash");

        token.IsActive(Now).ShouldBeFalse();
        token.ReplacedByTokenHash.ShouldBe("next-hash");
    }
}
