using System.Globalization;

namespace StockFlow.Domain.Common;

/// <summary>
/// A non-negative monetary amount with at most two decimal places.
/// The system works with a single currency, so the currency is implicit.
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    public const int DecimalPlaces = 2;

    private Money(decimal amount) => Amount = amount;

    public static Money Zero => new(0m);

    public decimal Amount { get; }

    public static Money From(decimal amount)
    {
        if (amount < 0)
        {
            throw new InvalidDomainValueException(nameof(Money), "Money amount cannot be negative.");
        }

        if (decimal.Round(amount, DecimalPlaces) != amount)
        {
            throw new InvalidDomainValueException(nameof(Money), "Money amount cannot have more than two decimal places.");
        }

        return new Money(amount);
    }

    public static Money FromCents(long cents) => From(cents / 100m);

    public long ToCents() => decimal.ToInt64(Amount * 100m);

    public Money Multiply(int quantity)
    {
        Guard.NotNegative(quantity, "Quantity");
        return new Money(Amount * quantity);
    }

    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    public int CompareTo(Money other) => Amount.CompareTo(other.Amount);

    public override string ToString() => Amount.ToString("0.00", CultureInfo.InvariantCulture);
}
