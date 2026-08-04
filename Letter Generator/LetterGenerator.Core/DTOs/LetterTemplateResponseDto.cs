using System;
using System.Collections.Generic;

namespace LetterGenerator.Core.DTOs
{
    public class LetterTemplateResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string ProgramType { get; set; } = null!;
        public string BodyHtml { get; set; } = null!;
        public string? BaseCss { get; set; }
        public string? DefaultHeaderLogoUrl { get; set; }
        public string? DefaultSignatureImageUrl { get; set; }
        public string? DefaultSignatoryName { get; set; }
        public string? DefaultSignatoryTitle { get; set; }
        public string? PdfUrl { get; set; }
        public List<TemplateFieldDto> TemplateFields { get; set; } = new();
        public DateTime CreatedAt { get; set; }
        public DateTime LastModified { get; set; }
    }
}
