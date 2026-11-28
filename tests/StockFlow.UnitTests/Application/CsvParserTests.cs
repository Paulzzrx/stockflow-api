using StockFlow.Application.Features.Import;

namespace StockFlow.UnitTests.Application;

public class CsvParserTests
{
    [Fact]
    public void Parses_quoted_fields_with_commas_and_escaped_quotes()
    {
        var record = Parse("a,\"b, with comma\",\"say \"\"hi\"\"\"").ShouldHaveSingleItem();

        record.Fields.ShouldBe(["a", "b, with comma", "say \"hi\""]);
    }

    [Fact]
    public void Reports_the_line_where_each_record_starts()
    {
        var records = Parse("h1,h2\r\n\"multi\nline\",x\r\nlast,y\r\n");

        records.Select(r => r.LineNumber).ShouldBe([1, 2, 4]);
        records[1].Fields[0].ShouldBe("multi\nline");
    }

    [Fact]
    public void Skips_blank_lines_but_keeps_line_numbers()
    {
        var records = Parse("h\n\nvalue\n");

        records.Count.ShouldBe(2);
        records[1].LineNumber.ShouldBe(3);
    }

    [Fact]
    public void Keeps_empty_trailing_fields() =>
        Parse("a,,").ShouldHaveSingleItem().Fields.ShouldBe(["a", "", ""]);

    private static List<CsvRecord> Parse(string csv) => CsvParser.Parse(new StringReader(csv)).ToList();
}
