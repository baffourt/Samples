using System;

namespace LetterGenerator.Core.Entities
{
    public class BatchJob
    {
        public Guid Id { get; set; }
        public int LetterTemplateId { get; set; }
        public LetterTemplate LetterTemplate { get; set; } = null!;
        public string CreatedBy { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string OutputMode { get; set; } = null!; // Print or Email
        public int TotalRecords { get; set; }
        public int CompletedRecords { get; set; }
        public int FailedRecords { get; set; }
        public string Status { get; set; } = "Pending"; // Pending, Running, Completed, Failed
        public string? ResultLocation { get; set; }
        public string? ErrorDetails { get; set; }
    }
}
