using System.Collections.Generic;

namespace LetterGenerator.Api.DTOs
{
    public class UpdateTemplateFieldMappingsDto
    {
        public List<TemplateFieldMappingDto> FieldMappings { get; set; } = new();
    }
}
