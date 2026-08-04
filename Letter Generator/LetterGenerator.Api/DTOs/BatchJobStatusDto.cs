using System;

namespace LetterGenerator.Api.DTOs
{
    public class BatchJobStatusDto
    {
        public Guid Id { get; set; }
        public string Status { get; set; } = null!;
        public string OutputMode { get; set; } = null!;
        public int TotalRecords { get; set; }
        public int CompletedRecords { get; set; }
        public int FailedRecords { get; set; }
        public string? ResultLocation { get; set; }
        public string? ErrorDetails { get; set; }
    }
}
