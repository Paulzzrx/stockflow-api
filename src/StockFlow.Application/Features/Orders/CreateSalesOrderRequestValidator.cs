using FluentValidation;
using StockFlow.Domain.Orders;

namespace StockFlow.Application.Features.Orders;

public sealed class CreateSalesOrderRequestValidator : AbstractValidator<CreateSalesOrderRequest>
{
    public const int MaxLines = 100;

    public CreateSalesOrderRequestValidator()
    {
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(SalesOrder.CustomerNameMaxLength);
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Lines)
            .NotEmpty().WithMessage("An order needs at least one line.")
            .Must(lines => lines is null || lines.Count <= MaxLines).WithMessage($"An order can have at most {MaxLines} lines.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}
