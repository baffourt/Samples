namespace LetterGenerator.Core.DTOs
{
    public class TemplateFieldDto
    {
        public int Id { get; set; }
        public string FieldName { get; set; } = null!;
        public string Label { get; set; } = null!;
        public string FieldType { get; set; } = null!;
        public bool IsRequired { get; set; }
        public string? CsvColumnName { get; set; }
        public int DisplayOrder { get; set; }
    }
}
