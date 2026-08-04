using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace LetterGenerator.Api.Services
{
    public class NoOpEmailService : IEmailService
    {
        private readonly ILogger<NoOpEmailService> _logger;

        public NoOpEmailService(ILogger<NoOpEmailService> logger)
        {
            _logger = logger;
        }

        public Task SendEmailAsync(string toAddress, string subject, string body, byte[] attachmentBytes, string attachmentFileName)
        {
            _logger.LogInformation("Simulated email dispatch to {Email} with attachment {AttachmentFileName}", toAddress, attachmentFileName);

            try
            {
                var archiveFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "email-archive");
                Directory.CreateDirectory(archiveFolder);
                var fileName = $"{Guid.NewGuid():N}_{Path.GetFileName(attachmentFileName)}";
                var archivePath = Path.Combine(archiveFolder, fileName);
                File.WriteAllBytes(archivePath, attachmentBytes);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to archive simulated email attachment.");
            }

            return Task.CompletedTask;
        }
    }
}
