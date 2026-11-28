using System.Net;
using StockFlow.Application.Features.Auth;
using StockFlow.IntegrationTests.Infrastructure;

namespace StockFlow.IntegrationTests;

public sealed class RateLimitedApiFactory : StockFlowApiFactory
{
    public const int PermitLimit = 3;

    protected override int AuthPermitLimit => PermitLimit;
}

public class RateLimitingTests(RateLimitedApiFactory factory) : IClassFixture<RateLimitedApiFactory>
{
    [Fact]
    public async Task Login_is_rate_limited()
    {
        var client = factory.CreateClient();
        var request = new LoginRequest("nobody@example.com", "Wrong@Pass1");

        for (var attempt = 0; attempt < RateLimitedApiFactory.PermitLimit; attempt++)
        {
            await (await client.PostJsonAsync("/api/v1/auth/login", request)).ShouldHaveStatusAsync(HttpStatusCode.Unauthorized);
        }

        var limited = await client.PostJsonAsync("/api/v1/auth/login", request);

        await limited.ReadProblemAsync(HttpStatusCode.TooManyRequests);
    }
}
