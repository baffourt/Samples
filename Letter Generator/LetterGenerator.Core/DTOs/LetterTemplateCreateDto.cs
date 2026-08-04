using System;
using System.ComponentModel.DataAnnotations;

namespace LetterGenerator.Core.DTOs
{
    public class LetterTemplateCreateDto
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
        public string BodyHtml { get; set; } = null!;

        public string? BaseCss { get; set; }
        public string? DefaultHeaderLogoUrl { get; set; }
        public string? DefaultSignatureImageUrl { get; set; }
        public string? DefaultSignatoryName { get; set; }
        public string? DefaultSignatoryTitle { get; set; }
    }
}
