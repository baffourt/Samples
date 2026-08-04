using System;

namespace LetterGeneratorApp.Models.Entities
{
    public class AcroField
    {
        public int FieldId { get; set; }
        public int TemplateId { get; set; }
        public string FieldName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string FieldType { get; set; } = "Text"; // Text, MultilineText, Date, Number, Email, Checkbox, Radio, Dropdown, Signature
        public int PageNumber { get; set; } = 1;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public bool Required { get; set; }
        public string? DefaultValue { get; set; } = string.Empty;

        // Navigation property
        public Template? Template { get; set; }
    }
}
