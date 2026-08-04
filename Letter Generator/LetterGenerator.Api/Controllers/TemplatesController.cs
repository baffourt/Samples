using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using LetterGenerator.Infrastructure.Data;
using LetterGenerator.Core.Entities;
using LetterGenerator.Core.DTOs;
using LetterGenerator.Api.DTOs;
using LetterGenerator.Api.Helpers;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System;
using System.IO;
using LetterGenerator.Api.Services;

namespace LetterGenerator.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TemplatesController : ControllerBase
    {
        private readonly LetterGeneratorDbContext _context;
        private readonly ILogger<TemplatesController> _logger;
        private readonly IFileScanService _fileScanService;

        private readonly ICsvTemplateValidationService _csvValidationService;

        public TemplatesController(
            LetterGeneratorDbContext context,
            ILogger<TemplatesController> logger,
            IFileScanService fileScanService,
            ICsvTemplateValidationService csvValidationService)
        {
            _context = context;
            _logger = logger;
            _fileScanService = fileScanService;
            _csvValidationService = csvValidationService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<LetterTemplateResponseDto>>> GetTemplates()
        {
            _logger.LogInformation("Retrieving all active templates from database.");
            
            var templates = await _context.LetterTemplates
                .Include(t => t.AssociatedAssets)
                .Where(t => t.IsActive)
                .ToListAsync();

            var result = templates.Select(t => 
                {
                    var pdfAsset = t.AssociatedAssets.FirstOrDefault(a => a.AssetType == "PdfTemplate");
                    return new LetterTemplateResponseDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Description = t.Description,
                        ProgramType = t.ProgramType,
                        BodyHtml = t.BodyHtml,
                        BaseCss = t.BaseCss,
                        DefaultHeaderLogoUrl = t.DefaultHeaderLogoUrl,
                        DefaultSignatureImageUrl = t.DefaultSignatureImageUrl,
                        DefaultSignatoryName = t.DefaultSignatoryName,
                        DefaultSignatoryTitle = t.DefaultSignatoryTitle,
                        PdfUrl = pdfAsset != null ? pdfAsset.Url : null,
                        TemplateFields = t.TemplateFields.Select(f => new LetterGenerator.Core.DTOs.TemplateFieldDto
                        {
                            Id = f.Id,
                            FieldName = f.FieldName,
                            Label = f.Label,
                            FieldType = f.FieldType,
                            IsRequired = f.IsRequired,
                            CsvColumnName = f.CsvColumnName,
                            DisplayOrder = f.DisplayOrder
                        }).ToList(),
                        CreatedAt = t.CreatedAt,
                        LastModified = t.LastModified
                    };
                })
                .ToList();

            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<LetterTemplateResponseDto>> GetTemplate(int id)
        {
            _logger.LogInformation("Retrieving template ID {TemplateId}", id);

            var template = await _context.LetterTemplates
                .Include(t => t.TemplateFields)
                .Include(t => t.AssociatedAssets)
                .FirstOrDefaultAsync(t => t.Id == id && t.IsActive);
            if (template == null)
            {
                _logger.LogWarning("Template ID {TemplateId} not found or is inactive.", id);
                return Problem(
                    detail: "Template not found.",
                    statusCode: 404,
                    title: "Template Not Found"
                );
            }

            var pdfAsset = template.AssociatedAssets.FirstOrDefault(a => a.AssetType == "PdfTemplate");
            var responseDto = new LetterTemplateResponseDto
            {
                Id = template.Id,
                Name = template.Name,
                Description = template.Description,
                ProgramType = template.ProgramType,
                BodyHtml = template.BodyHtml,
                BaseCss = template.BaseCss,
                DefaultHeaderLogoUrl = template.DefaultHeaderLogoUrl,
                DefaultSignatureImageUrl = template.DefaultSignatureImageUrl,
                DefaultSignatoryName = template.DefaultSignatoryName,
                DefaultSignatoryTitle = template.DefaultSignatoryTitle,
                PdfUrl = pdfAsset != null ? pdfAsset.Url : null,
                TemplateFields = template.TemplateFields.Select(f => new LetterGenerator.Core.DTOs.TemplateFieldDto
                {
                    Id = f.Id,
                    FieldName = f.FieldName,
                    Label = f.Label,
                    FieldType = f.FieldType,
                    IsRequired = f.IsRequired,
                    CsvColumnName = f.CsvColumnName,
                    DisplayOrder = f.DisplayOrder
                }).ToList(),
                CreatedAt = template.CreatedAt,
                LastModified = template.LastModified
            };

            return Ok(responseDto);
        }

        [HttpPost]
        public async Task<ActionResult<LetterTemplateResponseDto>> CreateTemplate(LetterTemplateCreateDto createDto)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }
            _logger.LogInformation("Creating new template with name '{TemplateName}' for program type '{ProgramType}'", 
                createDto.Name, createDto.ProgramType);

            createDto.BodyHtml = SimpleHtmlSanitizer.Sanitize(createDto.BodyHtml ?? string.Empty);

            var template = new LetterTemplate
            {
                Name = createDto.Name,
                Description = createDto.Description,
                ProgramType = createDto.ProgramType,
                BodyHtml = createDto.BodyHtml,
                BaseCss = createDto.BaseCss,
                DefaultHeaderLogoUrl = createDto.DefaultHeaderLogoUrl,
                DefaultSignatureImageUrl = createDto.DefaultSignatureImageUrl,
                DefaultSignatoryName = createDto.DefaultSignatoryName,
                DefaultSignatoryTitle = createDto.DefaultSignatoryTitle,
                CreatedAt = DateTime.UtcNow,
                LastModified = DateTime.UtcNow,
                IsActive = true
            };

            try
            {
                _context.LetterTemplates.Add(template);
                await _context.SaveChangesAsync();

                var responseDto = new LetterTemplateResponseDto
                {
                    Id = template.Id,
                    Name = template.Name,
                    Description = template.Description,
                    ProgramType = template.ProgramType,
                    BodyHtml = template.BodyHtml,
                    BaseCss = template.BaseCss,
                    DefaultHeaderLogoUrl = template.DefaultHeaderLogoUrl,
                    DefaultSignatureImageUrl = template.DefaultSignatureImageUrl,
                    DefaultSignatoryName = template.DefaultSignatoryName,
                    DefaultSignatoryTitle = template.DefaultSignatoryTitle,
                    CreatedAt = template.CreatedAt,
                    LastModified = template.LastModified
                };

                _logger.LogInformation("Successfully created template ID {TemplateId}", template.Id);
                return CreatedAtAction(nameof(GetTemplate), new { id = template.Id }, responseDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while saving new template '{TemplateName}'", createDto.Name);
                return Problem(
                    detail: $"Unable to create template: {ex.Message}",
                    statusCode: 500,
                    title: "Template Creation Failed"
                );
            }
        }

        [HttpPost("upload")]
        public async Task<ActionResult<TemplateUploadResponseDto>> UploadTemplate([FromForm] UploadPdfTemplateRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }
            _logger.LogInformation("Uploading PDF template '{TemplateName}' for program '{ProgramType}'", request.Name, request.ProgramType);

            if (request.TemplateFile == null || request.TemplateFile.Length == 0)
            {
                return Problem(
                    detail: "A PDF template file is required.",
                    statusCode: 400,
                    title: "Template Upload Failed"
                );
            }

            if (!request.TemplateFile.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase) &&
                !request.TemplateFile.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                return Problem(
                    detail: "Only PDF files are supported for template upload.",
                    statusCode: 400,
                    title: "Invalid File Type"
                );
            }

            const long MAX_FILE_BYTES = 10 * 1024 * 1024;

            if (request.TemplateFile.Length > MAX_FILE_BYTES)
            {
                return Problem(
                    detail: "Uploaded file exceeds the maximum allowed size of 10 MB.",
                    statusCode: StatusCodes.Status413PayloadTooLarge,
                    title: "File Too Large"
                );
            }

            var uploadFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
            Directory.CreateDirectory(uploadFolder);

            var safeFileName = Path.GetFileName(request.TemplateFile.FileName);
            var storedFileName = $"{Guid.NewGuid():N}_{safeFileName}";
            var storedFilePath = Path.Combine(uploadFolder, storedFileName);

            await using (var mem = new MemoryStream())
            {
                await request.TemplateFile.CopyToAsync(mem);
                mem.Position = 0;

                if (_fileScanService != null)
                {
                    var scan = await _fileScanService.ScanAsync(mem);
                    if (!scan.IsClean)
                    {
                        _logger.LogWarning("Uploaded file failed antivirus scan: {Result}", scan.RawResult);
                        return Problem(
                            detail: "Uploaded file failed virus scan and was rejected.",
                            statusCode: 400,
                            title: "Upload Rejected"
                        );
                    }
                }

                mem.Position = 0;
                await using (var stream = new FileStream(storedFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await mem.CopyToAsync(stream);
                }
            }

            var template = new LetterTemplate
            {
                Name = request.Name,
                Description = request.Description,
                ProgramType = request.ProgramType,
                BodyHtml = "<!-- PDF template uploaded. Configure custom fields during CSV mapping step. -->",
                BaseCss = string.Empty,
                DefaultHeaderLogoUrl = request.DefaultHeaderLogoUrl,
                DefaultSignatureImageUrl = request.DefaultSignatureImageUrl,
                DefaultSignatoryName = request.DefaultSignatoryName,
                DefaultSignatoryTitle = request.DefaultSignatoryTitle,
                CreatedAt = DateTime.UtcNow,
                LastModified = DateTime.UtcNow,
                IsActive = true,
                TemplateFields = new List<TemplateField>() // No automatic field detection
            };

            _logger.LogInformation("Uploaded PDF template '{TemplateName}' without automatic field detection. Fields will be created manually during CSV mapping.", request.Name);

            var templateAsset = new TemplateAsset
            {
                Name = request.Name,
                AssetType = "PdfTemplate",
                Url = $"/uploads/{storedFileName}",
                FileKey = storedFileName,
                ProgramType = request.ProgramType,
                LetterTemplate = template
            };

            _context.TemplateAssets.Add(templateAsset);
            await _context.SaveChangesAsync();

            var response = new TemplateUploadResponseDto
            {
                TemplateId = template.Id,
                TemplateAssetId = templateAsset.Id,
                UploadedTemplateUrl = templateAsset.Url,
                Message = "Template uploaded successfully. Configure custom fields during CSV mapping."
            };

            _logger.LogInformation("Uploaded PDF template ID {TemplateId} with asset ID {TemplateAssetId}", 
                response.TemplateId, response.TemplateAssetId);
            return CreatedAtAction(nameof(GetTemplate), new { id = template.Id }, response);
        }

        [HttpPut("{templateId}/fields")]
        public async Task<IActionResult> UpdateTemplateFieldMappings(int templateId, UpdateTemplateFieldMappingsDto updateRequest)
        {
            var template = await _context.LetterTemplates
                .Include(t => t.TemplateFields)
                .FirstOrDefaultAsync(t => t.Id == templateId && t.IsActive);

            if (template == null)
            {
                return Problem(detail: "Template not found.", statusCode: 404, title: "Template Not Found");
            }

            foreach (var mapping in updateRequest.FieldMappings)
            {
                var field = template.TemplateFields.FirstOrDefault(f => f.Id == mapping.FieldId);
                if (field == null)
                {
                    continue;
                }

                field.CsvColumnName = mapping.CsvColumnName;
                field.IsRequired = mapping.IsRequired;
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("{templateId}/customfields")]
        public async Task<ActionResult<IEnumerable<CustomFieldDefinitionDto>>> GetCustomFields(int templateId)
        {
            _logger.LogInformation("Retrieving custom fields for template ID {TemplateId}", templateId);

            var template = await _context.LetterTemplates
                .Include(t => t.CustomFieldDefinitions)
                .FirstOrDefaultAsync(t => t.Id == templateId && t.IsActive);

            if (template == null)
            {
                return Problem(detail: "Template not found.", statusCode: 404, title: "Template Not Found");
            }

            var customFields = template.CustomFieldDefinitions
                .OrderBy(f => f.DisplayOrder)
                .Select(f => new CustomFieldDefinitionDto
                {
                    Id = f.Id,
                    FieldName = f.FieldName,
                    Label = f.Label,
                    FieldType = f.FieldType,
                    PageNumber = f.PageNumber,
                    X = f.X,
                    Y = f.Y,
                    Width = f.Width,
                    Height = f.Height,
                    FontSize = f.FontSize,
                    FontFamily = f.FontFamily,
                    TextAlignment = f.TextAlignment,
                    TextColor = f.TextColor,
                    IsRequired = f.IsRequired,
                    CsvColumnName = f.CsvColumnName,
                    DisplayOrder = f.DisplayOrder
                })
                .ToList();

            return Ok(customFields);
        }

        [HttpPost("{templateId}/customfields")]
        public async Task<ActionResult<CustomFieldDefinitionDto>> CreateCustomField(int templateId, CreateCustomFieldDefinitionDto createDto)
        {
            _logger.LogInformation("Creating custom field '{FieldName}' for template ID {TemplateId}", createDto.FieldName, templateId);

            var template = await _context.LetterTemplates
                .FirstOrDefaultAsync(t => t.Id == templateId && t.IsActive);

            if (template == null)
            {
                return Problem(detail: "Template not found.", statusCode: 404, title: "Template Not Found");
            }

            var customField = new CustomFieldDefinition
            {
                FieldName = createDto.FieldName,
                Label = createDto.Label,
                FieldType = createDto.FieldType,
                PageNumber = createDto.PageNumber,
                X = createDto.X,
                Y = createDto.Y,
                Width = createDto.Width,
                Height = createDto.Height,
                FontSize = createDto.FontSize,
                FontFamily = createDto.FontFamily,
                TextAlignment = createDto.TextAlignment,
                TextColor = createDto.TextColor,
                IsRequired = createDto.IsRequired,
                CsvColumnName = createDto.CsvColumnName,
                DisplayOrder = createDto.DisplayOrder,
                LetterTemplateId = templateId,
                CreatedAt = DateTime.UtcNow,
                LastModified = DateTime.UtcNow
            };

            _context.CustomFieldDefinitions.Add(customField);
            await _context.SaveChangesAsync();

            var responseDto = new CustomFieldDefinitionDto
            {
                Id = customField.Id,
                FieldName = customField.FieldName,
                Label = customField.Label,
                FieldType = customField.FieldType,
                PageNumber = customField.PageNumber,
                X = customField.X,
                Y = customField.Y,
                Width = customField.Width,
                Height = customField.Height,
                FontSize = customField.FontSize,
                FontFamily = customField.FontFamily,
                TextAlignment = customField.TextAlignment,
                TextColor = customField.TextColor,
                IsRequired = customField.IsRequired,
                CsvColumnName = customField.CsvColumnName,
                DisplayOrder = customField.DisplayOrder
            };

            _logger.LogInformation("Successfully created custom field ID {FieldId} for template ID {TemplateId}", customField.Id, templateId);
            return CreatedAtAction(nameof(GetCustomFields), new { templateId }, responseDto);
        }

        [HttpPut("{templateId}/customfields/{fieldId}")]
        public async Task<ActionResult<CustomFieldDefinitionDto>> UpdateCustomField(int templateId, int fieldId, UpdateCustomFieldDefinitionDto updateDto)
        {
            _logger.LogInformation("Updating custom field ID {FieldId} for template ID {TemplateId}", fieldId, templateId);

            var customField = await _context.CustomFieldDefinitions
                .FirstOrDefaultAsync(f => f.Id == fieldId && f.LetterTemplateId == templateId);

            if (customField == null)
            {
                return Problem(detail: "Custom field not found.", statusCode: 404, title: "Custom Field Not Found");
            }

            if (updateDto.FieldName != null) customField.FieldName = updateDto.FieldName;
            if (updateDto.Label != null) customField.Label = updateDto.Label;
            if (updateDto.FieldType != null) customField.FieldType = updateDto.FieldType;
            if (updateDto.PageNumber.HasValue) customField.PageNumber = updateDto.PageNumber.Value;
            if (updateDto.X.HasValue) customField.X = updateDto.X.Value;
            if (updateDto.Y.HasValue) customField.Y = updateDto.Y.Value;
            if (updateDto.Width.HasValue) customField.Width = updateDto.Width.Value;
            if (updateDto.Height.HasValue) customField.Height = updateDto.Height.Value;
            if (updateDto.FontSize.HasValue) customField.FontSize = updateDto.FontSize.Value;
            if (updateDto.FontFamily != null) customField.FontFamily = updateDto.FontFamily;
            if (updateDto.TextAlignment != null) customField.TextAlignment = updateDto.TextAlignment;
            if (updateDto.TextColor != null) customField.TextColor = updateDto.TextColor;
            if (updateDto.IsRequired.HasValue) customField.IsRequired = updateDto.IsRequired.Value;
            if (updateDto.CsvColumnName != null) customField.CsvColumnName = updateDto.CsvColumnName;
            if (updateDto.DisplayOrder.HasValue) customField.DisplayOrder = updateDto.DisplayOrder.Value;

            customField.LastModified = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var responseDto = new CustomFieldDefinitionDto
            {
                Id = customField.Id,
                FieldName = customField.FieldName,
                Label = customField.Label,
                FieldType = customField.FieldType,
                PageNumber = customField.PageNumber,
                X = customField.X,
                Y = customField.Y,
                Width = customField.Width,
                Height = customField.Height,
                FontSize = customField.FontSize,
                FontFamily = customField.FontFamily,
                TextAlignment = customField.TextAlignment,
                TextColor = customField.TextColor,
                IsRequired = customField.IsRequired,
                CsvColumnName = customField.CsvColumnName,
                DisplayOrder = customField.DisplayOrder
            };

            _logger.LogInformation("Successfully updated custom field ID {FieldId}", fieldId);
            return Ok(responseDto);
        }

        [HttpDelete("{templateId}/customfields/{fieldId}")]
        public async Task<IActionResult> DeleteCustomField(int templateId, int fieldId)
        {
            _logger.LogInformation("Deleting custom field ID {FieldId} for template ID {TemplateId}", fieldId, templateId);

            var customField = await _context.CustomFieldDefinitions
                .FirstOrDefaultAsync(f => f.Id == fieldId && f.LetterTemplateId == templateId);

            if (customField == null)
            {
                return Problem(detail: "Custom field not found.", statusCode: 404, title: "Custom Field Not Found");
            }

            _context.CustomFieldDefinitions.Remove(customField);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully deleted custom field ID {FieldId}", fieldId);
            return NoContent();
        }

        [HttpPost("{templateId}/validate-csv")]
        public async Task<ActionResult<CsvValidationReportDto>> ValidateTemplateCsv(int templateId, [FromForm] IFormFile csvFile)
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                return Problem(detail: "A CSV file is required for validation.", statusCode: 400, title: "CSV Validation Failed");
            }

            try
            {
                var report = await _csvValidationService.ValidateTemplateCsvAsync(templateId, csvFile);
                return Ok(report);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "CSV validation error for template ID {TemplateId}.", templateId);
                return Problem(detail: ex.Message, statusCode: 400, title: "Invalid CSV File");
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "CSV validation requested for missing template ID {TemplateId}.", templateId);
                return Problem(detail: ex.Message, statusCode: 404, title: "Template Not Found");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error validating CSV for template ID {TemplateId}.", templateId);
                return Problem(detail: ex.Message, statusCode: 500, title: "CSV Validation Failed");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTemplate(int id, LetterTemplateCreateDto updateDto)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }
            _logger.LogInformation("Updating template ID {TemplateId} with details for '{TemplateName}'", id, updateDto.Name);

            var template = await _context.LetterTemplates.FindAsync(id);
            if (template == null || !template.IsActive)
            {
                _logger.LogWarning("Template ID {TemplateId} not found or is inactive for update.", id);
                return Problem(
                    detail: "Template not found.",
                    statusCode: 404,
                    title: "Template Not Found"
                );
            }

            template.Name = updateDto.Name;
            template.Description = updateDto.Description;
            template.ProgramType = updateDto.ProgramType;
            template.BodyHtml = updateDto.BodyHtml;
            template.BaseCss = updateDto.BaseCss;
            template.DefaultHeaderLogoUrl = updateDto.DefaultHeaderLogoUrl;
            template.DefaultSignatureImageUrl = updateDto.DefaultSignatureImageUrl;
            template.DefaultSignatoryName = updateDto.DefaultSignatoryName;
            template.DefaultSignatoryTitle = updateDto.DefaultSignatoryTitle;
            template.LastModified = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Successfully updated template ID {TemplateId}", id);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating template ID {TemplateId}", id);
                return Problem(
                    detail: $"Unable to update template: {ex.Message}",
                    statusCode: 500,
                    title: "Template Update Failed"
                );
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTemplate(int id)
        {
            _logger.LogInformation("Request to delete template ID {TemplateId}", id);

            var template = await _context.LetterTemplates.FindAsync(id);
            if (template == null)
            {
                _logger.LogWarning("Template ID {TemplateId} not found for deletion.", id);
                return Problem(
                    detail: "Template not found.",
                    statusCode: 404,
                    title: "Template Not Found"
                );
            }

            template.IsActive = false;
            template.LastModified = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Successfully soft-deleted template ID {TemplateId}", id);
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting template ID {TemplateId}", id);
                return Problem(
                    detail: $"Unable to delete template: {ex.Message}",
                    statusCode: 500,
                    title: "Template Deletion Failed"
                );
            }
        }
    }
}
