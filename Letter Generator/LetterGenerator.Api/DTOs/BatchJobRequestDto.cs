using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace LetterGenerator.Api.DTOs
{
    public class BatchJobRequestDto
    {
        [Required]
        public int TemplateId { get; set; }

        public string? CreatedBy { get; set; }

        [Required]
        public IFormFile CsvFile { get; set; } = null!;

        [Required]
        public string OutputMode { get; set; } = null!; // Print or Email

        [Required]
        public string ProcessMode { get; set; } = "All"; // All | ValidOnly | FlaggedWithBlanks

        public string? EmailSubject { get; set; }
        public string? EmailBody { get; set; }
    }
}
