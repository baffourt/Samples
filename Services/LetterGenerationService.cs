using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using LetterGeneratorApp.Data;

namespace LetterGeneratorApp.Services
{
    public class LetterGenerationService : ILetterGenerationService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfService _pdfService;

        public LetterGenerationService(ApplicationDbContext context, IPdfService pdfService)
        {
            _context = context;
            _pdfService = pdfService;
        }

        public async Task<byte[]> GenerateLetterAsync(int templateId, Dictionary<string, string> fieldValues)
        {
            var template = await _context.Templates.FindAsync(templateId);
            if (template == null || !File.Exists(template.FilePath))
                throw new FileNotFoundException("Template PDF not found");

            // Fills fields and flattens them to make the form read-only/static
            return _pdfService.GenerateFilledPdf(template.FilePath, fieldValues);
        }
    }
}
