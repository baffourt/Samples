namespace LetterGenerator.Api.DTOs
{
    public class TemplateFieldMappingDto
    {
        public int FieldId { get; set; }
        public string? CsvColumnName { get; set; }
        public bool IsRequired { get; set; }
    }
}
