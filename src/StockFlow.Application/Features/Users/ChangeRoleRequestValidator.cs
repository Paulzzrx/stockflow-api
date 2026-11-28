using FluentValidation;

namespace StockFlow.Application.Features.Users;

public sealed class ChangeRoleRequestValidator : AbstractValidator<ChangeRoleRequest>
{
    public ChangeRoleRequestValidator() => RuleFor(x => x.Role).IsInEnum();
}
