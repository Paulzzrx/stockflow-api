using FluentValidation;
using StockFlow.Domain.Catalog;

namespace StockFlow.Application.Features.Suppliers;

public sealed class SupplierRequestValidator : AbstractValidator<SupplierRequest>
{
    public SupplierRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(Supplier.NameMaxLength);
        RuleFor(x => x.ContactEmail)
            .EmailAddress()
            .MaximumLength(Supplier.EmailMaxLength)
            .When(x => !string.IsNullOrWhiteSpace(x.ContactEmail));
        RuleFor(x => x.Phone).MaximumLength(Supplier.PhoneMaxLength);
    }
}
