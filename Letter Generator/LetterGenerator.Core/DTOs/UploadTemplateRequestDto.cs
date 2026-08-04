using System.Collections.Generic;

namespace LetterGenerator.Core.DTOs
{
    public class UploadTemplateRequestDto
    {
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string ProgramType { get; set; } = null!;
        public string? TemplateFileName { get; set; }
        public byte[]? TemplateFileContent { get; set; }
        public string? DefaultHeaderLogoUrl { get; set; }
        public string? DefaultSignatureImageUrl { get; set; }
        public string? DefaultSignatoryName { get; set; }
        public string? DefaultSignatoryTitle { get; set; }
    }
}
