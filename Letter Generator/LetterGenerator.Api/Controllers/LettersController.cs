using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using LetterGenerator.Infrastructure.Data;
using LetterGenerator.Infrastructure.Services;
using LetterGenerator.Core.Entities;
using LetterGenerator.Core.DTOs;
using LetterGenerator.Core.Interfaces;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace LetterGenerator.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LettersController : ControllerBase
    {
        private readonly LetterGeneratorDbContext _context;
        private readonly IPdfGeneratorService _pdfGeneratorService;
        private readonly CoordinatePdfGeneratorService _coordinatePdfGeneratorService;
        private readonly ILogger<LettersController> _logger;

        public LettersController(
            LetterGeneratorDbContext context, 
            IPdfGeneratorService pdfGeneratorService,
            CoordinatePdfGeneratorService coordinatePdfGeneratorService,
            ILogger<LettersController> logger)
        {
            _context = context;
            _pdfGeneratorService = pdfGeneratorService;
            _coordinatePdfGeneratorService = coordinatePdfGeneratorService;
            _logger = logger;
        }

        private async Task<string> CompileTemplateHtmlAsync(LetterTemplate template, GenerateLetterRequestDto request)
        {
            var contextData = new Dictionary<string, object>(request.TemplateData);

            if (!contextData.ContainsKey("HeaderLogoUrl") && !string.IsNullOrEmpty(template.DefaultHeaderLogoUrl))
                contextData["HeaderLogoUrl"] = template.DefaultHeaderLogoUrl;
            
            if (!contextData.ContainsKey("SignatureImageUrl") && !string.IsNullOrEmpty(template.DefaultSignatureImageUrl))
                contextData["SignatureImageUrl"] = template.DefaultSignatureImageUrl;
            
            if (!contextData.ContainsKey("SignatoryName") && !string.IsNullOrEmpty(template.DefaultSignatoryName))
                contextData["SignatoryName"] = template.DefaultSignatoryName;
            
            if (!contextData.ContainsKey("SignatoryTitle") && !string.IsNullOrEmpty(template.DefaultSignatoryTitle))
                contextData["SignatoryTitle"] = template.DefaultSignatoryTitle;

            contextData["SystemDate"] = DateTime.UtcNow.ToString("MMMM dd, yyyy");

            var compiledBody = await _pdfGeneratorService.CompileHtmlAsync(template.BodyHtml, contextData);
            var baseCss = template.BaseCss ?? GetDefaultCssStyles();

            return $@"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <title>{template.Name}</title>
    <style>
        {baseCss}
    </style>
</head>
<body>
    <div class=""document-container"">
        {compiledBody}
    </div>
</body>
</html>";
        }

        [HttpPost("preview-html")]
        public async Task<ActionResult<string>> PreviewHtml(GenerateLetterRequestDto request)
        {
          if (!ModelState.IsValid)
          {
            return ValidationProblem(ModelState);
          }
            var template = await _context.LetterTemplates.FindAsync(request.TemplateId);
            if (template == null || !template.IsActive)
            {
                _logger.LogWarning("Template preview-html failed: Template ID {TemplateId} not found or inactive.", request.TemplateId);
                return Problem(
                    detail: "Template not found.",
                    statusCode: 404,
                    title: "Template Not Found"
                );
            }

            try
            {
                var compiledHtml = await CompileTemplateHtmlAsync(template, request);
                return Content(compiledHtml, "text/html");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Template compilation error for template ID {TemplateId}.", request.TemplateId);
                return Problem(
                    detail: $"Template compilation error: {ex.Message}",
                    statusCode: 400,
                    title: "Compilation Error"
                );
            }
        }

        [HttpPost("preview-pdf")]
        public async Task<IActionResult> PreviewPdf(GenerateLetterRequestDto request)
        {
          if (!ModelState.IsValid)
          {
            return ValidationProblem(ModelState);
          }
            var template = await _context.LetterTemplates.FindAsync(request.TemplateId);
            if (template == null || !template.IsActive)
            {
                _logger.LogWarning("Template preview-pdf failed: Template ID {TemplateId} not found or inactive.", request.TemplateId);
                return Problem(
                    detail: "Template not found.",
                    statusCode: 404,
                    title: "Template Not Found"
                );
            }

            try
            {
                var compiledHtml = await CompileTemplateHtmlAsync(template, request);
                var pdfBytes = await _pdfGeneratorService.GeneratePdfFromHtmlAsync(compiledHtml);
                return File(pdfBytes, "application/pdf", $"Preview_{template.Name.Replace(" ", "_")}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PDF generation error for template ID {TemplateId}.", request.TemplateId);
                return Problem(
                    detail: $"PDF generation error: {ex.Message}",
                    statusCode: 400,
                    title: "PDF Render Error"
                );
            }
        }

        [HttpPost("generate")]
        public async Task<IActionResult> GenerateLetter(GenerateLetterRequestDto request)
        {
          if (!ModelState.IsValid)
          {
            return ValidationProblem(ModelState);
          }
            var template = await _context.LetterTemplates.FindAsync(request.TemplateId);
            if (template == null || !template.IsActive)
            {
                _logger.LogWarning("Letter generation failed: Template ID {TemplateId} not found or inactive.", request.TemplateId);
                return Problem(
                    detail: "Template not found.",
                    statusCode: 404,
                    title: "Template Not Found"
                );
            }

            _logger.LogInformation("Generating official letter for recipient {RecipientId} ({RecipientName}) using template ID {TemplateId}", 
                request.RecipientId, request.RecipientName, template.Id);

            var log = new GeneratedLetterLog
            {
                Id = Guid.NewGuid(),
                LetterTemplateId = template.Id,
                RecipientId = request.RecipientId,
                RecipientName = request.RecipientName,
                RecipientEmail = request.RecipientEmail,
                GeneratedBy = User.Identity?.Name ?? "Admin",
                GeneratedAt = DateTime.UtcNow,
                Status = "Pending"
            };

            try
            {
                var compiledHtml = await CompileTemplateHtmlAsync(template, request);
                log.CompiledHtml = compiledHtml;

                var pdfBytes = await _pdfGeneratorService.GeneratePdfFromHtmlAsync(compiledHtml);

                log.Status = "Success";
                _context.GeneratedLetterLogs.Add(log);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully generated and logged letter with entry ID {LogId} for recipient {RecipientId}", log.Id, request.RecipientId);
                return File(pdfBytes, "application/pdf", $"{request.RecipientId}_{template.Name.Replace(" ", "_")}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed letter generation pipeline for recipient {RecipientId}", request.RecipientId);
                
                log.Status = "Failed";
                log.ErrorDetails = ex.ToString();
                log.CompiledHtml = log.CompiledHtml ?? "Failed prior to full compilation";
                _context.GeneratedLetterLogs.Add(log);
                await _context.SaveChangesAsync();

                return Problem(
                    detail: $"PDF generation error: {ex.Message}",
                    statusCode: 400,
                    title: "Letter Pipeline Exception"
                );
            }
        }

        [HttpPost("generate-coordinates")]
        public async Task<IActionResult> GenerateLetterWithCoordinates(GenerateLetterRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var template = await _context.LetterTemplates
                .Include(t => t.AssociatedAssets)
                .Include(t => t.CustomFieldDefinitions)
                .FirstOrDefaultAsync(t => t.Id == request.TemplateId && t.IsActive);

            if (template == null)
            {
                _logger.LogWarning("Coordinate-based letter generation failed: Template ID {TemplateId} not found or inactive.", request.TemplateId);
                return Problem(
                    detail: "Template not found.",
                    statusCode: 404,
                    title: "Template Not Found"
                );
            }

            // Check if template has custom field definitions
            if (!template.CustomFieldDefinitions.Any())
            {
                _logger.LogWarning("Template ID {TemplateId} has no custom field definitions for coordinate-based generation.", request.TemplateId);
                return Problem(
                    detail: "Template has no custom field definitions. Please create fields using the PDF viewer.",
                    statusCode: 400,
                    title: "No Custom Fields"
                );
            }

            // Get the PDF template file
            var pdfAsset = template.AssociatedAssets.FirstOrDefault(a => a.AssetType == "PdfTemplate");
            if (pdfAsset == null)
            {
                _logger.LogWarning("Template ID {TemplateId} has no PDF template asset.", request.TemplateId);
                return Problem(
                    detail: "Template has no PDF file.",
                    statusCode: 404,
                    title: "PDF Template Not Found"
                );
            }

            _logger.LogInformation("Generating coordinate-based letter for recipient {RecipientId} using template ID {TemplateId}", 
                request.RecipientId, template.Id);

            var log = new GeneratedLetterLog
            {
                Id = Guid.NewGuid(),
                LetterTemplateId = template.Id,
                RecipientId = request.RecipientId,
                RecipientName = request.RecipientName,
                RecipientEmail = request.RecipientEmail,
                GeneratedBy = User.Identity?.Name ?? "Admin",
                GeneratedAt = DateTime.UtcNow,
                Status = "Pending"
            };

            try
            {
                // Get the PDF file path
                var pdfFilePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", pdfAsset.Url.TrimStart('/'));
                
                if (!System.IO.File.Exists(pdfFilePath))
                {
                    _logger.LogError("PDF template file not found at path: {PdfPath}", pdfFilePath);
                    throw new FileNotFoundException($"PDF template file not found: {pdfFilePath}");
                }

                // Convert template data to dictionary
                var fieldData = request.TemplateData.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.ToString() ?? string.Empty
                );

                // Read the PDF template
                using var pdfStream = new FileStream(pdfFilePath, FileMode.Open, FileAccess.Read);
                
                // Generate PDF using coordinates
                var pdfBytes = await _coordinatePdfGeneratorService.GeneratePdfFromCoordinatesAsync(
                    pdfStream,
                    template.CustomFieldDefinitions,
                    fieldData
                );

                log.Status = "Success";
                _context.GeneratedLetterLogs.Add(log);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Successfully generated coordinate-based letter with entry ID {LogId} for recipient {RecipientId}", log.Id, request.RecipientId);
                return File(pdfBytes, "application/pdf", $"{request.RecipientId}_{template.Name.Replace(" ", "_")}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed coordinate-based letter generation for recipient {RecipientId}", request.RecipientId);
                
                log.Status = "Failed";
                log.ErrorDetails = ex.ToString();
                log.CompiledHtml = "Failed during coordinate-based PDF generation";
                _context.GeneratedLetterLogs.Add(log);
                await _context.SaveChangesAsync();

                return Problem(
                    detail: $"Coordinate-based PDF generation error: {ex.Message}",
                    statusCode: 400,
                    title: "Letter Generation Exception"
                );
            }
        }

        private string GetDefaultCssStyles()
        {
            return @"
*, *::before, *::after {
  box-sizing: border-box;
  margin: 0;
  padding: 0;
}

body {
  font-family: 'Georgia', 'Times New Roman', Times, serif;
  font-size: 10pt;
  line-height: 1.55;
  color: #1a1a1a;
  -webkit-font-smoothing: antialiased;
}

@page {
  size: A4 portrait;
  margin: 0;
}

@media screen {
  body {
    background-color: #f0f2f5;
    display: flex;
    justify-content: center;
    padding: 20px;
  }
  
  .document-container {
    box-shadow: 0 10px 25px rgba(0, 0, 0, 0.15);
    border-radius: 4px;
  }
}

.document-container {
  background: #ffffff;
  width: 210mm;
  height: 297mm;
  padding: 20mm 35mm 20mm 20mm;
  position: relative;
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.right-accent-bar {
  position: absolute;
  top: 0;
  right: 0;
  bottom: 0;
  width: 20mm;
  background-color: #005a70;
  display: flex;
  flex-direction: column;
  justify-content: flex-end;
  align-items: center;
  padding-bottom: 20mm;
}

.sda-logo-container {
  margin-bottom: 5mm;
}

.letter-header {
  margin-bottom: 6mm;
}

.logo-row {
  display: flex;
  align-items: center;
  gap: 15px;
}

.logo-box {
  flex-shrink: 0;
}

.header-text {
  flex-grow: 1;
}

.header-text h2 {
  font-family: 'Arial', sans-serif;
  font-size: 17pt;
  color: #005a70;
  font-weight: bold;
  letter-spacing: -0.5px;
  margin: 0;
}

.header-contacts {
  font-family: 'Arial', sans-serif;
  font-size: 7.5pt;
  color: #005a70;
  margin-top: 1mm;
  line-height: 1.3;
}

.header-divider {
  height: 2px;
  background-color: #005a70;
  margin-top: 3mm;
}

.letter-date {
  font-size: 10pt;
  margin-bottom: 4mm;
}

.recipient-address {
  font-size: 10pt;
  margin-bottom: 4mm;
  line-height: 1.4;
}

.salutation {
  font-size: 10pt;
  margin-bottom: 4mm;
}

.subject-line {
  font-weight: bold;
  text-decoration: underline;
  margin-bottom: 5mm;
}

.letter-body p {
  margin-bottom: 3.5mm;
  text-align: justify;
}

.callout-box {
  background-color: #f7fafc;
  border-left: 4px solid #005a70;
  padding: 3.5mm 4.5mm;
  margin: 4.5mm 0;
  font-size: 9.5pt;
  line-height: 1.4;
}

.callout-box h4 {
  font-family: 'Arial', sans-serif;
  color: #005a70;
  margin-bottom: 1.5mm;
  text-transform: uppercase;
}

.letter-footer {
  margin-top: auto;
  display: flex;
  justify-content: space-between;
  align-items: flex-end;
}

.signature-block {
  font-size: 10pt;
  line-height: 1.3;
}

.signature-img {
  height: 40px;
  max-width: 140px;
  object-fit: contain;
  margin-bottom: 1mm;
}

.signatory-details .name {
  font-weight: bold;
}

.signatory-details .title {
  font-size: 8.5pt;
  color: #4a5568;
}

.cc-block {
  margin-top: 3mm;
  font-size: 8.5pt;
  color: #4a5568;
  line-height: 1.3;
}

.acceptance-section {
  border-top: 1px dashed #cbd5e0;
  padding-top: 3mm;
  margin-top: 4mm;
  font-size: 9pt;
}

.acceptance-table {
  width: 100%;
  border-collapse: collapse;
  margin-top: 1.5mm;
}

.acceptance-table td {
  padding: 1mm 0;
  vertical-align: bottom;
}

.seal-cell {
  width: 90px;
  text-align: right;
}

.simulated-seal {
  display: inline-block;
  border: 1.5px dashed #005a70;
  border-radius: 50%;
  width: 75px;
  height: 75px;
  font-family: 'Arial', sans-serif;
  font-size: 6pt;
  text-align: center;
  color: #005a70;
  padding: 8px;
  line-height: 1.2;
  transform: rotate(-10deg);
}

.bottom-banner {
  position: absolute;
  bottom: 4mm;
  left: 20mm;
  right: 35mm;
  text-align: center;
  font-family: 'Arial', sans-serif;
  font-size: 7.5pt;
  color: #718096;
  border-top: 1px solid #e2e8f0;
  padding-top: 1.5mm;
  line-height: 1.3;
}
";
        }
    }
}
