using System.Collections.Generic;

namespace LetterGenerator.Api.DTOs
{
    public class CsvFlaggedRecordDto
    {
        public int RowIndex { get; set; }
        public Dictionary<string, string> Data { get; set; } = new Dictionary<string, string>();
        public IReadOnlyList<string> MissingFields { get; set; } = Array.Empty<string>();
    }
}
