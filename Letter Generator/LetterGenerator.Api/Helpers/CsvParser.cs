using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LetterGenerator.Api.Helpers
{
    public static class CsvParser
    {
        public sealed record CsvDocument(IReadOnlyList<string> Headers, IReadOnlyList<Dictionary<string, string>> Rows);

        public static CsvDocument Parse(string csvText)
        {
            var lines = csvText
                .Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.None)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToArray();

            if (lines.Length == 0)
            {
                return new CsvDocument(new List<string>(), new List<Dictionary<string, string>>());
            }

            var headers = SplitLine(lines[0]);
            var rows = new List<Dictionary<string, string>>();

            for (var lineIndex = 1; lineIndex < lines.Length; lineIndex++)
            {
                var values = SplitLine(lines[lineIndex]);
                var row = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
                for (var headerIndex = 0; headerIndex < headers.Count; headerIndex++)
                {
                    row[headers[headerIndex]] = headerIndex < values.Count ? values[headerIndex] : string.Empty;
                }
                rows.Add(row);
            }

            return new CsvDocument(headers, rows);
        }

        private static List<string> SplitLine(string line)
        {
            var values = new List<string>();
            var current = new StringBuilder();
            var inQuotes = false;

            for (var index = 0; index < line.Length; index++)
            {
                var character = line[index];

                if (character == '"')
                {
                    if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                    {
                        current.Append('"');
                        index++;
                        continue;
                    }

                    inQuotes = !inQuotes;
                    continue;
                }

                if (character == ',' && !inQuotes)
                {
                    values.Add(current.ToString().Trim());
                    current.Clear();
                    continue;
                }

                current.Append(character);
            }

            values.Add(current.ToString().Trim());
            return values;
        }

        public static string NormalizeHeader(string header)
        {
            return header?.Trim().ToLowerInvariant() ?? string.Empty;
        }
    }
}
