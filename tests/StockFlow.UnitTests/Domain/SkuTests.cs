using StockFlow.Domain.Common;
using StockFlow.Domain.Products;

namespace StockFlow.UnitTests.Domain;

public class SkuTests
{
    [Theory]
    [InlineData("abc", "ABC")]
    [InlineData("  elec-kb-001 ", "ELEC-KB-001")]
    [InlineData("123-456", "123-456")]
    public void Normalize_trims_and_upper_cases_valid_skus(string input, string expected) =>
        Sku.Normalize(input).ShouldBe(expected);

    [Theory]
    [InlineData("")]
    [InlineData("AB")]
    [InlineData("HAS SPACE")]
    [InlineData("-STARTS-WITH-HYPHEN")]
    [InlineData("SKU_WITH_UNDERSCORE")]
    [InlineData("THIS-SKU-IS-LONGER-THAN-32-CHARS-X")]
    public void Normalize_rejects_invalid_skus(string input)
    {
        Sku.IsValid(input).ShouldBeFalse();
        Should.Throw<InvalidDomainValueException>(() => Sku.Normalize(input));
    }
}
