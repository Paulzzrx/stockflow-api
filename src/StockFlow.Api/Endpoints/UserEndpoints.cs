using StockFlow.Api.Authorization;
using StockFlow.Api.Common;
using StockFlow.Application.Features.Users;

namespace StockFlow.Api.Endpoints;

internal static class UserEndpoints
{
    public static void MapUserEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/users").WithTags("Users").RequireAuthorization(Policies.AdminOnly);

        group.MapGet("/", async (UserService users, CancellationToken ct) => TypedResults.Ok(await users.ListAsync(ct)))
            .WithSummary("List users.");

        group.MapGet("/{id:guid}", async (Guid id, UserService users, CancellationToken ct) =>
                (await users.GetAsync(id, ct)).ToOk())
            .WithSummary("Get a user.")
            .Produces<UserDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:guid}/role", async (Guid id, ChangeRoleRequest request, UserService users, CancellationToken ct) =>
                (await users.ChangeRoleAsync(id, request, ct)).ToOk())
            .WithRequestValidation<ChangeRoleRequest>()
            .WithSummary("Change the role of a user.")
            .Produces<UserDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
