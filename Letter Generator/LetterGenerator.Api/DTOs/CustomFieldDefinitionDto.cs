namespace LetterGenerator.Api.DTOs
{
    public class CustomFieldDefinitionDto
    {
        public int Id { get; set; }
        public string FieldName { get; set; } = null!;
        public string Label { get; set; } = null!;
        public string FieldType { get; set; } = "Text";
        public int PageNumber { get; set; } = 1;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double FontSize { get; set; } = 12;
        public string? FontFamily { get; set; }
        public string TextAlignment { get; set; } = "left";
        public string? TextColor { get; set; }
        public bool IsRequired { get; set; }
        public string? CsvColumnName { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class CreateCustomFieldDefinitionDto
    {
        public string FieldName { get; set; } = null!;
        public string Label { get; set; } = null!;
        public string FieldType { get; set; } = "Text";
        public int PageNumber { get; set; } = 1;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double FontSize { get; set; } = 12;
        public string? FontFamily { get; set; }
        public string TextAlignment { get; set; } = "left";
        public string? TextColor { get; set; }
        public bool IsRequired { get; set; }
        public string? CsvColumnName { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class UpdateCustomFieldDefinitionDto
    {
        public string? FieldName { get; set; }
        public string? Label { get; set; }
        public string? FieldType { get; set; }
        public int? PageNumber { get; set; }
        public double? X { get; set; }
        public double? Y { get; set; }
        public double? Width { get; set; }
        public double? Height { get; set; }
        public double? FontSize { get; set; }
        public string? FontFamily { get; set; }
        public string? TextAlignment { get; set; }
        public string? TextColor { get; set; }
        public bool? IsRequired { get; set; }
        public string? CsvColumnName { get; set; }
        public int? DisplayOrder { get; set; }
    }
}