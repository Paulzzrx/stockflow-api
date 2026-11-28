using StockFlow.Api.Common;
using StockFlow.Application.Abstractions;
using StockFlow.Application.Features.Auth;
using StockFlow.Application.Features.Users;

namespace StockFlow.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/register", async (RegisterRequest request, AuthService auth, CancellationToken ct) =>
                (await auth.RegisterAsync(request, ct)).ToCreated(user => $"{EndpointMappings.ApiPrefix}/users/{user.Id}"))
            .WithRequestValidation<RegisterRequest>()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithSummary("Register a new account. Self-registered users get the Viewer role.")
            .Produces<UserDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/login", async (LoginRequest request, AuthService auth, CancellationToken ct) =>
                (await auth.LoginAsync(request, ct)).ToOk())
            .WithRequestValidation<LoginRequest>()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithSummary("Exchange credentials for an access token and a refresh token.")
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/refresh", async (RefreshTokenRequest request, AuthService auth, CancellationToken ct) =>
                (await auth.RefreshAsync(request, ct)).ToOk())
            .WithRequestValidation<RefreshTokenRequest>()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithSummary("Rotate a refresh token and get a new token pair.")
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", async (RefreshTokenRequest request, AuthService auth, CancellationToken ct) =>
                (await auth.LogoutAsync(request, ct)).ToNoContent())
            .WithRequestValidation<RefreshTokenRequest>()
            .WithSummary("Revoke a refresh token.")
            .Produces(StatusCodes.Status204NoContent);

        group.MapGet("/me", async (ICurrentUser currentUser, UserService users, CancellationToken ct) =>
                (await users.GetAsync(currentUser.RequireUserId(), ct)).ToOk())
            .RequireAuthorization()
            .WithSummary("Get the authenticated user.")
            .Produces<UserDto>();
    }
}
