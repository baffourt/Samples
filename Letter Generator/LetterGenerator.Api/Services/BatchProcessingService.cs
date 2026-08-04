using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LetterGenerator.Api.Helpers;
using LetterGenerator.Infrastructure.Data;
using LetterGenerator.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using LetterGenerator.Core.Interfaces;
using LetterGenerator.Api.DTOs;
using LetterGenerator.Core.DTOs;

namespace LetterGenerator.Api.Services
{
    public class BatchProcessingService : BackgroundService
    {
        private readonly IBatchJobQueue _jobQueue;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BatchProcessingService> _logger;
        private readonly IEmailService _emailService;

        public BatchProcessingService(
            IBatchJobQueue jobQueue,
            IServiceProvider serviceProvider,
            ILogger<BatchProcessingService> logger,
            IEmailService emailService)
        {
            _jobQueue = jobQueue;
            _serviceProvider = serviceProvider;
            _logger = logger;
            _emailService = emailService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("BatchProcessingService started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                var workItem = await _jobQueue.DequeueAsync(stoppingToken);
                if (workItem == null)
                {
                    continue;
                }

                await ProcessBatchAsync(workItem, stoppingToken);
            }
        }

        private async Task ProcessBatchAsync(BatchJobWorkItem workItem, CancellationToken cancellationToken)
        {
            using var scope = _serviceProvider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LetterGeneratorDbContext>();
            var pdfGeneratorService = scope.ServiceProvider.GetRequiredService<IPdfGeneratorService>();
            var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();

            var job = await db.BatchJobs.Include(b => b.LetterTemplate).FirstOrDefaultAsync(b => b.Id == workItem.BatchJobId, cancellationToken);
            if (job == null)
            {
                _logger.LogWarning("Batch job metadata not found for job ID {BatchJobId}.", workItem.BatchJobId);
                return;
            }

            job.Status = "Running";
            await db.SaveChangesAsync(cancellationToken);

            try
            {
                var pages = new List<byte[]>();
                var completed = 0;
                var failed = 0;
                var emailMode = workItem.OutputMode.Equals("Email", StringComparison.OrdinalIgnoreCase);

                for (var index = 0; index < workItem.Rows.Count; index++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var row = workItem.Rows[index];
                    var compiledHtml = await BuildLetterHtmlAsync(workItem.Fields, db, workItem.TemplateId, row, pdfGeneratorService);
                    var pdfBytes = await pdfGeneratorService.GeneratePdfFromHtmlAsync(compiledHtml);
                    pages.Add(pdfBytes);

                    if (emailMode)
                    {
                        var toEmail = row.TryGetValue("email", out var candidate) ? candidate : row.TryGetValue("RecipientEmail", out candidate) ? candidate : string.Empty;
                        if (string.IsNullOrWhiteSpace(toEmail))
                        {
                            failed++;
                        }
                        else
                        {
                            await _emailService.SendEmailAsync(toEmail, workItem.EmailSubject ?? "Your admission letter", workItem.EmailBody ?? "Please find your admission letter attached.", pdfBytes, $"AdmissionLetter_{row.GetValueOrDefault("studentId", index.ToString())}.pdf");
                            completed++;
                        }
                    }
                    else
                    {
                        completed++;
                    }

                    job.CompletedRecords = completed;
                    job.FailedRecords = failed;
                    await db.SaveChangesAsync(cancellationToken);
                }

                if (!emailMode)
                {
                    var mergedBytes = MergePdfDocuments(pages);
                    var outputFileName = $"batch_{job.Id}.pdf";
                    var outputPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "batch-pdfs");
                    Directory.CreateDirectory(outputPath);
                    var outputFile = Path.Combine(outputPath, outputFileName);
                    await File.WriteAllBytesAsync(outputFile, mergedBytes, cancellationToken);
                    job.ResultLocation = $"/batch-pdfs/{outputFileName}";
                }

                job.Status = "Completed";
                await db.SaveChangesAsync(cancellationToken);
                await auditService.RecordAsync(workItem.CreatedBy, "BatchCompleted", workItem.OutputMode, $"Processed {workItem.Rows.Count} records for template {job.LetterTemplate.Name}.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Batch job {BatchJobId} failed while processing.", workItem.BatchJobId);
                job.Status = "Failed";
                job.ErrorDetails = ex.ToString();
                await db.SaveChangesAsync(cancellationToken);
                await auditService.RecordAsync(workItem.CreatedBy, "BatchFailed", workItem.OutputMode, ex.Message);
            }
        }

        private static byte[] MergePdfDocuments(IReadOnlyList<byte[]> documents)
        {
            using var outputStream = new MemoryStream();
            using var writer = new PdfSharpCore.Pdf.PdfDocument();
            foreach (var documentBytes in documents)
            {
                using var inputStream = new MemoryStream(documentBytes);
                var inputDocument = PdfSharpCore.Pdf.IO.PdfReader.Open(inputStream, PdfSharpCore.Pdf.IO.PdfDocumentOpenMode.Import);
                for (var pageIndex = 0; pageIndex < inputDocument.PageCount; pageIndex++)
                {
                    writer.AddPage(inputDocument.Pages[pageIndex]);
                }
            }
            writer.Save(outputStream);
            return outputStream.ToArray();
        }

        private async Task<string> BuildLetterHtmlAsync(IEnumerable<TemplateFieldDto> fields, LetterGeneratorDbContext db, int templateId, Dictionary<string, string> row, IPdfGeneratorService pdfGeneratorService)
        {
            var template = await db.LetterTemplates
                .FirstOrDefaultAsync(t => t.Id == templateId);

            if (template == null)
            {
                throw new InvalidOperationException($"Template {templateId} not found.");
            }

            var data = row.ToDictionary(kvp => kvp.Key, kvp => (object)kvp.Value);
            foreach (var field in fields)
            {
                if (string.IsNullOrWhiteSpace(field.CsvColumnName))
                {
                    continue;
                }

                var key = field.CsvColumnName;
                if (!data.ContainsKey(key) && data.TryGetValue(field.FieldName, out var alternateValue))
                {
                    data[key] = alternateValue;
                }
            }

            return await pdfGeneratorService.CompileHtmlAsync(template.BodyHtml, data);
        }
    }
}
