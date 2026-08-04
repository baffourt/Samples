using System;

namespace LetterGenerator.Core.Entities
{
    public class TemplateAsset
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!; // e.g., "Main Campus Logo", "Dr. Smith Signature"
        public string AssetType { get; set; } = null!; // "Logo", "Signature", "Stamp", "Watermark"
        public string Url { get; set; } = null!; // Path/URL to the hosted asset
        public string? FileKey { get; set; } // S3/Blob storage file key
        
        public string? ProgramType { get; set; } // Scope asset to specific program type (e.g. "TVET")
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int? LetterTemplateId { get; set; }
        public LetterTemplate? LetterTemplate { get; set; }
    }
}
