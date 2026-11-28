using System.Net;
using System.Net.Http.Headers;
using StockFlow.Application.Features.Auth;
using StockFlow.Application.Features.Users;
using StockFlow.Domain.Users;
using StockFlow.IntegrationTests.Infrastructure;

namespace StockFlow.IntegrationTests;

public class AuthTests(StockFlowApiFactory factory) : IClassFixture<StockFlowApiFactory>
{
    private const string Password = "Sample@2026";

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        await response.ShouldHaveStatusAsync(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Registered_user_can_log_in_as_viewer()
    {
        var client = factory.CreateClient();
        var email = UniqueEmail();

        var registered = await (await client.PostJsonAsync("/api/v1/auth/register", new RegisterRequest(email, Password, "Jane Doe")))
            .ReadAsync<UserDto>(HttpStatusCode.Created);
        var auth = await (await client.PostJsonAsync("/api/v1/auth/login", new LoginRequest(email, Password)))
            .ReadAsync<AuthResponse>();

        registered.Role.ShouldBe(UserRole.Viewer);
        auth.AccessToken.ShouldNotBeNullOrWhiteSpace();
        auth.RefreshToken.ShouldNotBeNullOrWhiteSpace();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var me = await (await client.GetAsync("/api/v1/auth/me")).ReadAsync<UserDto>();
        me.Id.ShouldBe(registered.Id);
    }

    [Fact]
    public async Task Invalid_registration_returns_validation_problem()
    {
        var response = await factory.CreateClient().PostJsonAsync("/api/v1/auth/register", new RegisterRequest("not-an-email", "weak", ""));

        var problem = await response.ReadProblemAsync(HttpStatusCode.BadRequest);
        var errors = problem.GetProperty("errors");
        errors.TryGetProperty("email", out _).ShouldBeTrue();
        errors.TryGetProperty("password", out _).ShouldBeTrue();
        errors.TryGetProperty("fullName", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Duplicate_email_returns_conflict()
    {
        var client = factory.CreateClient();
        var request = new RegisterRequest(UniqueEmail(), Password, "Jane Doe");
        await (await client.PostJsonAsync("/api/v1/auth/register", request)).ShouldHaveStatusAsync(HttpStatusCode.Created);

        var problem = await (await client.PostJsonAsync("/api/v1/auth/register", request)).ReadProblemAsync(HttpStatusCode.Conflict);

        problem.GetProperty("code").GetString().ShouldBe("auth.email_taken");
    }

    [Fact]
    public async Task Wrong_password_returns_unauthorized_problem()
    {
        var response = await factory.CreateClient().PostJsonAsync(
            "/api/v1/auth/login", new LoginRequest(StockFlowApiFactory.DemoEmail(UserRole.Admin), "Wrong@Pass1"));

        var problem = await response.ReadProblemAsync(HttpStatusCode.Unauthorized);
        problem.GetProperty("code").GetString().ShouldBe("auth.invalid_credentials");
    }

    [Fact]
    public async Task Refresh_token_rotates_and_reuse_revokes_the_session()
    {
        var client = factory.CreateClient();
        var login = await (await client.PostJsonAsync(
                "/api/v1/auth/login", new LoginRequest(StockFlowApiFactory.DemoEmail(UserRole.Viewer), factory.DemoPassword)))
            .ReadAsync<AuthResponse>();

        var rotated = await (await client.PostJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(login.RefreshToken)))
            .ReadAsync<AuthResponse>();
        rotated.RefreshToken.ShouldNotBe(login.RefreshToken);

        var reuse = await client.PostJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(login.RefreshToken));
        (await reuse.ReadProblemAsync(HttpStatusCode.Unauthorized)).GetProperty("code").GetString().ShouldBe("auth.refresh_token_reused");

        var afterReuse = await client.PostJsonAsync("/api/v1/auth/refresh", new RefreshTokenRequest(rotated.RefreshToken));
        await afterReuse.ShouldHaveStatusAsync(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Protected_endpoint_without_token_returns_unauthorized()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/products");

        await response.ShouldHaveStatusAsync(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiJ9.e30.invalid");

        var response = await client.GetAsync("/api/v1/auth/me");

        await response.ShouldHaveStatusAsync(HttpStatusCode.Unauthorized);
    }

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";
}
