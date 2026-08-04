using System;

namespace LetterGenerator.Core.Entities
{
    public class GeneratedLetterLog
    {
        public Guid Id { get; set; }
        
        public int LetterTemplateId { get; set; }
        public LetterTemplate LetterTemplate { get; set; } = null!;

        public string RecipientId { get; set; } = null!; // e.g. Student ID
        public string RecipientName { get; set; } = null!;
        public string RecipientEmail { get; set; } = null!;

        public string CompiledHtml { get; set; } = null!; // The compiled HTML structure with data populated
        public string? PdfStorageUrl { get; set; } // Blob URL for final PDF
        
        public string GeneratedBy { get; set; } = null!; // Username/Admin ID
        public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = null!; // "Success", "Failed"
        public string? ErrorDetails { get; set; }
    }
}
