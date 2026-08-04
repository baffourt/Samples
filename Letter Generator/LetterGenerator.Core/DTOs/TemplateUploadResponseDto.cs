using System.Collections.Generic;

namespace LetterGenerator.Core.DTOs
{
    public class TemplateUploadResponseDto
    {
        public int TemplateId { get; set; }
        public int TemplateAssetId { get; set; }
        public string UploadedTemplateUrl { get; set; } = null!;
        public string Message { get; set; } = "Template uploaded successfully. Configure custom fields during CSV mapping.";
    }
}
