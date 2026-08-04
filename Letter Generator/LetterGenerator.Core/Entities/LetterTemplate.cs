using System;
using System.Collections.Generic;

namespace LetterGenerator.Core.Entities
{
    public class LetterTemplate
    {
        public int Id { get; set; }
        
        public string Name { get; set; } = null!; // e.g., "Undergraduate Admission - Main Campus"
        public string Description { get; set; } = null!;
        public string ProgramType { get; set; } = null!; // e.g., "TVET", "Degree", "Graduate"
        
        public string BodyHtml { get; set; } = null!; // HTML with Handlebars placeholders
        public string? BaseCss { get; set; } // Optional template-specific overrides
        
        public string? DefaultHeaderLogoUrl { get; set; }
        public string? DefaultSignatureImageUrl { get; set; }
        public string? DefaultSignatoryName { get; set; }
        public string? DefaultSignatoryTitle { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        public ICollection<TemplateAsset> AssociatedAssets { get; set; } = new List<TemplateAsset>();
        public ICollection<TemplateField> TemplateFields { get; set; } = new List<TemplateField>();
        public ICollection<CustomFieldDefinition> CustomFieldDefinitions { get; set; } = new List<CustomFieldDefinition>();
        public ICollection<GeneratedLetterLog> GeneratedLogs { get; set; } = new List<GeneratedLetterLog>();
        public ICollection<BatchJob> BatchJobs { get; set; } = new List<BatchJob>();
    }
}
