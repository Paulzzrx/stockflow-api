using StockFlow.Domain.Common;

namespace StockFlow.UnitTests.Domain;

public class MoneyTests
{
    [Fact]
    public void From_rejects_negative_amounts() =>
        Should.Throw<InvalidDomainValueException>(() => Money.From(-0.01m));

    [Fact]
    public void From_rejects_more_than_two_decimal_places() =>
        Should.Throw<InvalidDomainValueException>(() => Money.From(10.005m));

    [Fact]
    public void Amounts_are_normalized_to_two_decimal_places() =>
        Money.From(12.5m).ToString().ShouldBe("12.50");

    [Fact]
    public void Multiply_and_add_keep_exact_values()
    {
        var total = Money.From(0.10m).Multiply(3) + Money.From(0.20m);

        total.ShouldBe(Money.From(0.50m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(189900)]
    public void Cents_round_trip_without_loss(long cents) =>
        Money.FromCents(cents).ToCents().ShouldBe(cents);
}
