using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace LetterGenerator.Api.DTOs
{
    public class UploadPdfTemplateRequest
    {
        [Required]
        [StringLength(200, MinimumLength = 3)]
        public string Name { get; set; } = null!;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string ProgramType { get; set; } = null!;

        [Required]
        public IFormFile TemplateFile { get; set; } = null!;
        public string? DefaultHeaderLogoUrl { get; set; }
        public string? DefaultSignatureImageUrl { get; set; }
        public string? DefaultSignatoryName { get; set; }
        public string? DefaultSignatoryTitle { get; set; }
    }
}
