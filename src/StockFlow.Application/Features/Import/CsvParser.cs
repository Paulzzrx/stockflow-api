using System.Text;

namespace StockFlow.Application.Features.Import;

public sealed record CsvRecord(int LineNumber, IReadOnlyList<string> Fields);

/// <summary>
/// Minimal RFC 4180 reader: comma separated, double-quoted fields, escaped quotes ("") and
/// line breaks inside quoted fields. Blank lines are skipped. Line numbers are 1-based and
/// point to the line where each record starts.
/// </summary>
public static class CsvParser
{
    public static IEnumerable<CsvRecord> Parse(TextReader reader)
    {
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var line = 1;
        var recordStartLine = 1;
        var recordHasContent = false;

        int current;
        while ((current = reader.Read()) != -1)
        {
            var c = (char)current;

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (reader.Peek() == '"')
                    {
                        reader.Read();
                        field.Append('"');
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    if (c == '\n')
                    {
                        line++;
                    }

                    field.Append(c);
                }

                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    recordHasContent = true;
                    break;
                case ',':
                    fields.Add(field.ToString());
                    field.Clear();
                    recordHasContent = true;
                    break;
                case '\r':
                    break;
                case '\n':
                    if (recordHasContent || field.Length > 0)
                    {
                        fields.Add(field.ToString());
                        yield return new CsvRecord(recordStartLine, fields.ToArray());
                    }

                    fields.Clear();
                    field.Clear();
                    recordHasContent = false;
                    line++;
                    recordStartLine = line;
                    break;
                default:
                    field.Append(c);
                    recordHasContent = true;
                    break;
            }
        }

        if (recordHasContent || field.Length > 0)
        {
            fields.Add(field.ToString());
            yield return new CsvRecord(recordStartLine, fields.ToArray());
        }
    }
}
