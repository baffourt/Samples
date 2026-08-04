using System.Collections.Generic;

namespace LetterGenerator.Api.DTOs
{
    public class TemplateUploadResponse
    {
        public string TemplateId { get; set; } = null!;
        public string FileName { get; set; } = null!;
        public string Message { get; set; } = "Template uploaded successfully. Configure custom fields during CSV mapping.";
    }
}
