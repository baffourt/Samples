using System;
using System.Collections.Generic;

namespace LetterGeneratorApp.Models.Entities
{
    public class Template
    {
        public int TemplateId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public DateTime DateCreated { get; set; } = DateTime.UtcNow;
        public DateTime LastModified { get; set; } = DateTime.UtcNow;

        // Navigation property
        public ICollection<AcroField> AcroFields { get; set; } = new List<AcroField>();
    }
}
