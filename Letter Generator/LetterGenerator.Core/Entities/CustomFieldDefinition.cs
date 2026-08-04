using System;

namespace LetterGenerator.Core.Entities
{
    public class CustomFieldDefinition
    {
        public int Id { get; set; }
        public int LetterTemplateId { get; set; }
        public LetterTemplate? LetterTemplate { get; set; }

        public string FieldName { get; set; } = null!;
        public string Label { get; set; } = null!;
        public string FieldType { get; set; } = "Text"; // Text, Date, Number, etc.
        
        // PDF Coordinates for field placement
        public int PageNumber { get; set; } = 1;
        public double X { get; set; } // X coordinate in PDF
        public double Y { get; set; } // Y coordinate in PDF
        public double Width { get; set; } // Field width
        public double Height { get; set; } // Field height
        
        // Text formatting properties
        public double FontSize { get; set; } = 12;
        public string? FontFamily { get; set; } = "Helvetica";
        public string TextAlignment { get; set; } = "left"; // left, center, right
        public string? TextColor { get; set; } = "#000000";
        
        public bool IsRequired { get; set; }
        public string? CsvColumnName { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime LastModified { get; set; } = DateTime.UtcNow;
    }
}