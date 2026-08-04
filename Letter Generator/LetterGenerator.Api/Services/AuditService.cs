using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LetterGenerator.Api.DTOs;
using LetterGenerator.Infrastructure.Data;
using LetterGenerator.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LetterGenerator.Api.Services
{
    public class AuditService : IAuditService
    {
        private readonly LetterGeneratorDbContext _context;
        private readonly ILogger<AuditService> _logger;

        public AuditService(LetterGeneratorDbContext context, ILogger<AuditService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task RecordAsync(string userId, string activityType, string subject, string details)
        {
            var entry = new AuditLog
            {
                UserId = userId,
                ActivityType = activityType,
                Subject = subject,
                Details = details,
                Timestamp = System.DateTime.UtcNow
            };

            _context.Add(entry);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Recorded audit event {ActivityType} for user {UserId}", activityType, userId);
        }

        public async Task<IReadOnlyList<AuditLogDto>> GetRecentAsync(int count = 50)
        {
            return await _context.Set<AuditLog>()
                .OrderByDescending(log => log.Timestamp)
                .Take(count)
                .Select(log => new AuditLogDto
                {
                    Id = log.Id,
                    UserId = log.UserId,
                    ActivityType = log.ActivityType,
                    Subject = log.Subject,
                    Details = log.Details,
                    Timestamp = log.Timestamp
                })
                .ToListAsync();
        }
    }
}
