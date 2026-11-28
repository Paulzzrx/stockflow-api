using FluentValidation;
using StockFlow.Domain.Inventory;

namespace StockFlow.Application.Features.Warehouses;

public sealed class CreateWarehouseRequestValidator : AbstractValidator<CreateWarehouseRequest>
{
    public CreateWarehouseRequestValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(Warehouse.CodeMaxLength)
            .Matches("^[A-Za-z0-9-]+$").WithMessage("Code may only contain letters, digits or hyphens.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Warehouse.NameMaxLength);
        RuleFor(x => x.Location).MaximumLength(Warehouse.LocationMaxLength);
    }
}

public sealed class UpdateWarehouseRequestValidator : AbstractValidator<UpdateWarehouseRequest>
{
    public UpdateWarehouseRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Warehouse.NameMaxLength);
        RuleFor(x => x.Location).MaximumLength(Warehouse.LocationMaxLength);
    }
}
