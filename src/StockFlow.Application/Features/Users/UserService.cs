using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;

namespace StockFlow.Application.Features.Users;

public sealed class UserService(IUserRepository users, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken cancellationToken = default) =>
        (await users.ListAsync(cancellationToken)).Select(user => user.ToDto()).ToList();

    public async Task<Result<UserDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);
        return user is null ? Error.NotFound("User", id) : user.ToDto();
    }

    public async Task<Result<UserDto>> ChangeRoleAsync(Guid id, ChangeRoleRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return Error.NotFound("User", id);
        }

        user.ChangeRole(request.Role);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return user.ToDto();
    }
}
