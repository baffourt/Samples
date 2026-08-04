using System;
using System.Collections.Generic;
using LetterGenerator.Core.DTOs;

namespace LetterGenerator.Api.Services
{
    public class BatchJobWorkItem
    {
        public int TemplateId { get; set; }
        public string CreatedBy { get; set; } = null!;
        public string OutputMode { get; set; } = null!;
        public string? EmailSubject { get; set; }
        public string? EmailBody { get; set; }
        public string CsvText { get; set; } = null!;
        public List<Dictionary<string, string>> Rows { get; set; } = new List<Dictionary<string, string>>();
        public List<TemplateFieldDto> Fields { get; set; } = new List<TemplateFieldDto>();
        public Guid BatchJobId { get; set; }
    }
}
