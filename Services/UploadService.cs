using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using LetterGeneratorApp.Data;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Services
{
    public class UploadService : IUploadService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPdfService _pdfService;
        private readonly IWebHostEnvironment _env;

        public UploadService(ApplicationDbContext context, IPdfService pdfService, IWebHostEnvironment env)
        {
            _context = context;
            _pdfService = pdfService;
            _env = env;
        }

        public async Task<Template> UploadTemplateAsync(IFormFile file, string name)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Invalid file");

            var extension = Path.GetExtension(file.FileName);
            var isPdfExtension = string.Equals(extension, ".pdf", StringComparison.OrdinalIgnoreCase);
            var isPdfContentType = string.IsNullOrEmpty(file.ContentType) ||
                string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase);
            if (!isPdfExtension || !isPdfContentType)
                throw new ArgumentException("Only PDF files can be uploaded as templates.");

            // Verify the file actually starts with the PDF file signature (%PDF-), not just a
            // renamed non-PDF file. Cheap, reliable first line of defense before it ever touches disk.
            using (var headerStream = file.OpenReadStream())
            {
                var header = new byte[5];
                var read = await headerStream.ReadAsync(header, 0, 5);
                var signature = System.Text.Encoding.ASCII.GetString(header, 0, read);
                if (read < 5 || signature != "%PDF-")
                    throw new ArgumentException("The uploaded file does not appear to be a valid PDF.");
            }

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var template = new Template
            {
                Name = string.IsNullOrEmpty(name) ? Path.GetFileNameWithoutExtension(file.FileName) : name,
                // Store absolute path on disk so services can read/write directly
                FilePath = filePath,
                IsDefault = false,
                DateCreated = DateTime.UtcNow,
                LastModified = DateTime.UtcNow
            };

            _context.Templates.Add(template);
            await _context.SaveChangesAsync();

            // Programmatically detect AcroFields in the uploaded PDF and save to metadata database
            var scannedFields = _pdfService.ScanPdfFields(template.FilePath);
            foreach (var f in scannedFields)
            {
                f.TemplateId = template.TemplateId;
                _context.AcroFields.Add(f);
            }
            await _context.SaveChangesAsync();

            return template;
        }
    }
}

