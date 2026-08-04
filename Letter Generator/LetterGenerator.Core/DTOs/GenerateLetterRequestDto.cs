using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LetterGenerator.Core.DTOs
{
    public class GenerateLetterRequestDto
    {
        [Range(1, int.MaxValue)]
        public int TemplateId { get; set; }

        [Required]
        [StringLength(100)]
        public string RecipientId { get; set; } = null!;

        [Required]
        [StringLength(200)]
        public string RecipientName { get; set; } = null!;

        [Required]
        [EmailAddress]
        public string RecipientEmail { get; set; } = null!;

        public Dictionary<string, object> TemplateData { get; set; } = new();

        public bool IncludeDraftWatermark { get; set; }
    }
}
