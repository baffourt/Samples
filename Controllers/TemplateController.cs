using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using LetterGeneratorApp.Models.Entities;
using LetterGeneratorApp.Services;

namespace LetterGeneratorApp.Controllers
{
    public class TemplateController : Controller
    {
        private readonly ITemplateService _templateService;
        private readonly IAcroFieldService _acroFieldService;
        private readonly IUploadService _uploadService;
        private readonly IPreviewService _previewService;
        private readonly IWebHostEnvironment _env;
        private readonly Microsoft.Extensions.Logging.ILogger<TemplateController> _logger;

        public TemplateController(
            ITemplateService templateService,
            IAcroFieldService acroFieldService,
            IUploadService uploadService,
            IPreviewService previewService,
            IWebHostEnvironment env,
            ILogger<TemplateController> logger)
        {
            _templateService = templateService;
            _acroFieldService = acroFieldService;
            _uploadService = uploadService;
            _previewService = previewService;
            _env = env;
            _logger = logger;
        }

        // Library page
        public async Task<IActionResult> Index()
        {
            var templates = await _templateService.GetAllTemplatesAsync();
            return View(templates);
        }

        // Editor page
        public async Task<IActionResult> Editor(int id)
        {
            var template = await _templateService.GetTemplateByIdAsync(id);
            if (template == null)
                return NotFound();

            return View(template);
        }

        // Serve PDF file bytes
        [HttpGet]
        public async Task<IActionResult> FileData(int id)
        {
            var template = await _templateService.GetTemplateByIdAsync(id);
            if (template == null)
                return NotFound();

            var filePath = ResolvePath(template.FilePath);
            if (!System.IO.File.Exists(filePath))
                return NotFound();

            var bytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(bytes, "application/pdf");
        }

        private string ResolvePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            if (Path.IsPathRooted(path)) return path;

            // If path begins with 'wwwroot' trim it and combine with WebRootPath
            var trimmed = path.Replace("\\", "/");
            if (trimmed.StartsWith("wwwroot/", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("wwwroot", StringComparison.OrdinalIgnoreCase))
            {
                var rel = trimmed.Substring("wwwroot".Length).TrimStart('/','\\');
                return Path.Combine(_env.WebRootPath, rel);
            }

            // Otherwise try to combine with WebRootPath
            return Path.Combine(_env.WebRootPath, path);
        }

        // Save fields
        [HttpPost]
        public async Task<IActionResult> SaveFields(int templateId, [FromBody] List<AcroFieldSaveModel> fields)
        {
            try
            {
                var acroFields = fields.Select(f => new AcroField
                {
                    FieldName = f.FieldName,
                    DisplayName = string.IsNullOrEmpty(f.DisplayName) ? f.FieldName : f.DisplayName,
                    FieldType = f.FieldType,
                    PageNumber = f.PageNumber <= 0 ? 1 : f.PageNumber,
                    X = f.X,
                    Y = f.Y,
                    Width = f.Width,
                    Height = f.Height,
                    Required = f.Required,
                    DefaultValue = f.DefaultValue ?? string.Empty
                }).ToList();

                await _acroFieldService.SaveFieldsAsync(templateId, acroFields);
                return Json(new { success = true });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { success = false, message = "Template not found" });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Error saving fields for template {TemplateId}", templateId);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // Upload custom template
        [HttpPost]
        public async Task<IActionResult> Upload(IFormFile pdfFile, string name)
        {
            if (pdfFile == null || pdfFile.Length == 0)
                return BadRequest("Invalid PDF file");

            try
            {
                var template = await _uploadService.UploadTemplateAsync(pdfFile, name);
                return RedirectToAction("Editor", new { id = template.TemplateId });
            }
            catch (Exception ex)
            {
                return BadRequest($"Upload failed: {ex.Message}");
            }
        }

        // Rename template
        [HttpPost]
        public async Task<IActionResult> Rename(int id, [FromBody] RenameRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { message = "Template name cannot be empty." });

            try
            {
                var template = await _templateService.RenameTemplateAsync(id, request.Name);
                if (template == null)
                    return NotFound(new { message = "Template not found." });

                return Ok(new { message = "Template renamed successfully.", name = template.Name });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        public class RenameRequest
        {
            public string Name { get; set; } = string.Empty;
        }

        // Delete template
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _templateService.DeleteTemplateAsync(id);
            return RedirectToAction("Index");
        }

        // Generate dynamic filled preview
        [HttpPost]
        public async Task<IActionResult> FillPreview(int id, [FromBody] Dictionary<string, string> fieldValues)
        {
            try
            {
                var filledBytes = await _previewService.GeneratePreviewAsync(id, fieldValues);
                return File(filledBytes, "application/pdf");
            }
            catch (FileNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                return BadRequest($"Error filling PDF preview: {ex.Message}");
            }
        }
    }

    public class AcroFieldSaveModel
    {
        public string FieldName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string FieldType { get; set; } = "Text";
        public int PageNumber { get; set; } = 1;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public bool Required { get; set; }
        public string? DefaultValue { get; set; }
    }
}
