using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using LetterGeneratorApp.Data;
using Microsoft.AspNetCore.Hosting;
using System;

namespace LetterGeneratorApp.Services
{
    public class PreviewService : IPreviewService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfService _pdfService;
        private readonly IWebHostEnvironment _env;

        public PreviewService(ApplicationDbContext context, IPdfService pdfService, IWebHostEnvironment env)
        {
            _context = context;
            _pdfService = pdfService;
            _env = env;
        }

        public async Task<byte[]> GeneratePreviewAsync(int templateId, Dictionary<string, string> fieldValues)
        {
            var template = await _context.Templates.FindAsync(templateId);
            if (template == null)
                throw new FileNotFoundException("Template metadata not found");

            var filePath = ResolvePath(template.FilePath);
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Template PDF not found");

            return _pdfService.GenerateFilledPdf(filePath, fieldValues);
        }

        private string ResolvePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            if (Path.IsPathRooted(path)) return path;
            var trimmed = path.Replace("\\", "/");
            if (trimmed.StartsWith("wwwroot/", System.StringComparison.OrdinalIgnoreCase) || trimmed.Equals("wwwroot", System.StringComparison.OrdinalIgnoreCase))
            {
                var rel = trimmed.Substring("wwwroot".Length).TrimStart('/','\\');
                return Path.Combine(_env.WebRootPath, rel);
            }
            return Path.Combine(_env.WebRootPath, path);
        }
    }
}
