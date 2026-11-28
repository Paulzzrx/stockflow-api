namespace StockFlow.Domain.Common;

internal static class Guard
{
    public static string Required(string? value, string field, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new InvalidDomainValueException(field, $"{field} is required.");
        }

        return MaxLength(trimmed, field, maxLength);
    }

    public static string? Optional(string? value, string field, int maxLength)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : MaxLength(trimmed, field, maxLength);
    }

    public static int Positive(int value, string field)
    {
        if (value <= 0)
        {
            throw new InvalidDomainValueException(field, $"{field} must be greater than zero.");
        }

        return value;
    }

    public static int NotNegative(int value, string field)
    {
        if (value < 0)
        {
            throw new InvalidDomainValueException(field, $"{field} cannot be negative.");
        }

        return value;
    }

    public static Guid NotEmpty(Guid value, string field)
    {
        if (value == Guid.Empty)
        {
            throw new InvalidDomainValueException(field, $"{field} is required.");
        }

        return value;
    }

    private static string MaxLength(string value, string field, int maxLength)
    {
        if (value.Length > maxLength)
        {
            throw new InvalidDomainValueException(field, $"{field} must be at most {maxLength} characters.");
        }

        return value;
    }
}
