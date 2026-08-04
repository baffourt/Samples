using System;

namespace LetterGenerator.Core.Entities
{
    public class TemplateField
    {
        public int Id { get; set; }
        public int LetterTemplateId { get; set; }
        public LetterTemplate? LetterTemplate { get; set; }

        public string FieldName { get; set; } = null!;
        public string Label { get; set; } = null!;
        public string FieldType { get; set; } = null!;
        public bool IsRequired { get; set; }
        public string? CsvColumnName { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
