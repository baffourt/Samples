using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using LetterGeneratorApp.Data;
using Microsoft.AspNetCore.Hosting;
using System.IO;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Services
{
    public class AcroFieldService : IAcroFieldService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfService _pdfService;
        private readonly IWebHostEnvironment _env;
        private readonly Microsoft.Extensions.Logging.ILogger<AcroFieldService> _logger;

        public AcroFieldService(ApplicationDbContext context, IPdfService pdfService, IWebHostEnvironment env, Microsoft.Extensions.Logging.ILogger<AcroFieldService> logger)
        {
            _context = context;
            _pdfService = pdfService;
            _env = env;
            _logger = logger;
        }

        public async Task SaveFieldsAsync(int templateId, List<AcroField> fields)
        {
            var template = await _context.Templates
                .Include(t => t.AcroFields)
                .FirstOrDefaultAsync(t => t.TemplateId == templateId);

            if (template == null)
                throw new KeyNotFoundException("Template not found");

            // 1. Remove old fields
            _context.AcroFields.RemoveRange(template.AcroFields);
            await _context.SaveChangesAsync();

            // 2. Add new fields
            foreach (var f in fields)
            {
                f.TemplateId = templateId;
                _context.AcroFields.Add(f);
            }
            template.LastModified = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // 3. Rebuild physical AcroForm inside the PDF file
            var filePath = ResolvePath(template.FilePath);

            // If template is a default resource or file is not writable, copy to uploads and update template path
            var targetPath = filePath;
            try
            {
                if (template.IsDefault || !IsWritable(filePath))
                {
                    var uploads = Path.Combine(_env.WebRootPath, "uploads");
                    if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
                    var newPath = Path.Combine(uploads, $"{Guid.NewGuid()}_{Path.GetFileName(filePath)}");
                    File.Copy(filePath, newPath, true);
                    template.FilePath = newPath;
                    await _context.SaveChangesAsync();
                    targetPath = newPath;
                    _logger?.LogInformation("Copied template {TemplateId} to writable path {Path}", templateId, newPath);
                }

                _pdfService.SyncFieldsToPdf(targetPath, targetPath, fields);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to sync fields to PDF for template {TemplateId} (path: {Path})", templateId, targetPath);
                throw;
            }
        }

        private bool IsWritable(string path)
        {
            try
            {
                using (var stream = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                return true;
            }
            catch
            {
                return false;
            }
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
