using System.Collections.Generic;

namespace LetterGenerator.Api.DTOs
{
    public class CsvValidationReportDto
    {
        public int TotalRecords { get; set; }
        public int ValidCount { get; set; }
        public int FlaggedCount { get; set; }
        public IReadOnlyList<Dictionary<string, string>> ValidRecords { get; set; } = new List<Dictionary<string, string>>();
        public IReadOnlyList<CsvFlaggedRecordDto> FlaggedRecords { get; set; } = new List<CsvFlaggedRecordDto>();
    }
}
