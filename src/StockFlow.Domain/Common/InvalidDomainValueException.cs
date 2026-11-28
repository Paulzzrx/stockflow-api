namespace StockFlow.Domain.Common;

/// <summary>
/// Raised when a value supplied to the domain model is invalid for a specific field.
/// </summary>
public sealed class InvalidDomainValueException(string field, string message)
    : DomainException("invalid_value", message)
{
    public string Field { get; } = field;
}
