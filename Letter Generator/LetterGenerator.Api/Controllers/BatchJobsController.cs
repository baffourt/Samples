using System;
using System.Linq;
using System.Threading.Tasks;
using LetterGenerator.Api.DTOs;
using LetterGenerator.Api.Helpers;
using LetterGenerator.Api.Services;
using LetterGenerator.Core.DTOs;
using LetterGenerator.Core.Entities;
using LetterGenerator.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LetterGenerator.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BatchJobsController : ControllerBase
    {
        private readonly LetterGeneratorDbContext _context;
        private readonly IBatchJobQueue _jobQueue;
        private readonly ICsvTemplateValidationService _csvValidationService;
        private readonly ILogger<BatchJobsController> _logger;

        public BatchJobsController(
            LetterGeneratorDbContext context,
            IBatchJobQueue jobQueue,
            ICsvTemplateValidationService csvValidationService,
            ILogger<BatchJobsController> logger)
        {
            _context = context;
            _jobQueue = jobQueue;
            _csvValidationService = csvValidationService;
            _logger = logger;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BatchJobStatusDto>> GetBatchJobStatus(Guid id)
        {
            var job = await _context.BatchJobs.FindAsync(id);
            if (job == null)
            {
                return NotFound(new { Message = "Batch job not found." });
            }

            return Ok(new BatchJobStatusDto
            {
                Id = job.Id,
                Status = job.Status,
                OutputMode = job.OutputMode,
                TotalRecords = job.TotalRecords,
                CompletedRecords = job.CompletedRecords,
                FailedRecords = job.FailedRecords,
                ResultLocation = job.ResultLocation,
                ErrorDetails = job.ErrorDetails
            });
        }

        [HttpPost]
        public async Task<ActionResult<BatchJobStatusDto>> CreateBatchJob([FromForm] BatchJobRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var template = await _context.LetterTemplates
                .Include(t => t.TemplateFields)
                .FirstOrDefaultAsync(t => t.Id == request.TemplateId && t.IsActive);

            if (template == null)
            {
                return NotFound(new { Message = "Template not found." });
            }

            CsvValidationReportDto validationReport;
            try
            {
                validationReport = await _csvValidationService.ValidateTemplateCsvAsync(request.TemplateId, request.CsvFile);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "CSV validation failed for template {TemplateId}", request.TemplateId);
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected CSV validation error for template {TemplateId}", request.TemplateId);
                return StatusCode(500, new { Message = "Unable to validate CSV file." });
            }

            if (validationReport.FlaggedCount > 0 && request.ProcessMode == "All")
            {
                return BadRequest(validationReport);
            }

            var rowsToProcess = validationReport.ValidRecords
                .Select(row => new System.Collections.Generic.Dictionary<string, string>(row, System.StringComparer.OrdinalIgnoreCase))
                .ToList();

            if (validationReport.FlaggedCount > 0 && request.ProcessMode == "FlaggedWithBlanks")
            {
                foreach (var flagged in validationReport.FlaggedRecords)
                {
                    var filled = new System.Collections.Generic.Dictionary<string, string>(flagged.Data, System.StringComparer.OrdinalIgnoreCase);
                    foreach (var missingField in flagged.MissingFields)
                    {
                        var key = filled.Keys.FirstOrDefault(k => string.Equals(k, missingField, StringComparison.OrdinalIgnoreCase)) ?? missingField;
                        filled[key] = string.Empty;
                    }

                    rowsToProcess.Add(filled);
                }
            }

            var batchJob = new BatchJob
            {
                Id = Guid.NewGuid(),
                LetterTemplateId = template.Id,
                CreatedBy = request.CreatedBy ?? User?.Identity?.Name ?? "system",
                CreatedAt = DateTime.UtcNow,
                OutputMode = request.OutputMode,
                TotalRecords = validationReport.TotalRecords,
                CompletedRecords = 0,
                FailedRecords = 0,
                Status = "Pending"
            };

            _context.BatchJobs.Add(batchJob);
            await _context.SaveChangesAsync();

            var workItem = new BatchJobWorkItem
            {
                TemplateId = template.Id,
                CreatedBy = batchJob.CreatedBy,
                OutputMode = request.OutputMode,
                EmailSubject = request.EmailSubject,
                EmailBody = request.EmailBody,
                Rows = rowsToProcess,
                Fields = template.TemplateFields
                    .Select(field => new TemplateFieldDto
                    {
                        FieldName = field.FieldName,
                        Label = field.Label,
                        FieldType = field.FieldType,
                        IsRequired = field.IsRequired,
                        CsvColumnName = field.CsvColumnName,
                        DisplayOrder = field.DisplayOrder
                    })
                    .ToList(),
                BatchJobId = batchJob.Id
            };

            await _jobQueue.EnqueueAsync(workItem);
            _logger.LogInformation("Enqueued batch job {BatchJobId} for template {TemplateId}.", batchJob.Id, template.Id);

            return CreatedAtAction(nameof(GetBatchJobStatus), new { id = batchJob.Id }, new BatchJobStatusDto
            {
                Id = batchJob.Id,
                Status = batchJob.Status,
                OutputMode = batchJob.OutputMode,
                TotalRecords = batchJob.TotalRecords,
                CompletedRecords = batchJob.CompletedRecords,
                FailedRecords = batchJob.FailedRecords,
                ResultLocation = batchJob.ResultLocation
            });
        }
    }
}
