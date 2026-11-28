namespace StockFlow.Domain.Common;

/// <summary>
/// Raised when an operation would break a business rule of the domain model.
/// </summary>
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
