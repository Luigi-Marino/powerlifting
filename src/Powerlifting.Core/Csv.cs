using System.Text;

namespace Powerlifting.Core;

/// <summary>Minimal RFC 4180 CSV reader: quoted fields, escaped quotes, commas and newlines inside quotes.</summary>
public static class Csv
{
    public static IEnumerable<IReadOnlyList<string>> Parse(TextReader reader)
    {
        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false, any = false;
        int c;
        while ((c = reader.Read()) != -1)
        {
            char ch = (char)c;
            any = true;
            if (quoted)
            {
                if (ch == '"')
                {
                    if (reader.Peek() == '"') { field.Append('"'); reader.Read(); }
                    else quoted = false;
                }
                else field.Append(ch);
                continue;
            }

            switch (ch)
            {
                case '"': quoted = true; break;
                case ',': row.Add(field.ToString()); field.Clear(); break;
                case '\r': break;
                case '\n':
                    row.Add(field.ToString()); field.Clear();
                    if (row.Count > 1 || row[0].Length > 0) yield return row;
                    row = []; any = false;
                    break;
                default: field.Append(ch); break;
            }
        }
        if (any)
        {
            row.Add(field.ToString());
            if (row.Count > 1 || row[0].Length > 0) yield return row;
        }
    }

    public static IEnumerable<IReadOnlyList<string>> Parse(string text) => Parse(new StringReader(text));
}
