using StockFlow.Domain.Users;

namespace StockFlow.Application.Features.Users;

public sealed record UserDto(Guid Id, string Email, string FullName, UserRole Role, DateTime CreatedAt);

public sealed record ChangeRoleRequest(UserRole Role);

public static class UserMappings
{
    public static UserDto ToDto(this User user) =>
        new(user.Id, user.Email, user.FullName, user.Role, user.CreatedAt);
}
