using System.Text.RegularExpressions;
using StockFlow.Domain.Common;

namespace StockFlow.Domain.Products;

/// <summary>
/// Stock keeping unit rules: 3 to 32 upper-case letters, digits or hyphens, starting with a letter or digit.
/// </summary>
public static partial class Sku
{
    public const int MaxLength = 32;

    public static string Normalize(string? value)
    {
        var normalized = value?.Trim().ToUpperInvariant();
        if (normalized is null || !Pattern().IsMatch(normalized))
        {
            throw new InvalidDomainValueException(
                nameof(Sku),
                "SKU must be 3 to 32 characters long and contain only letters, digits or hyphens.");
        }

        return normalized;
    }

    public static bool IsValid(string? value) =>
        value is not null && Pattern().IsMatch(value.Trim().ToUpperInvariant());

    [GeneratedRegex("^[A-Z0-9][A-Z0-9-]{2,31}$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
