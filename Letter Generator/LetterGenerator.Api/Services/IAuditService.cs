using System.Collections.Generic;
using System.Threading.Tasks;
using LetterGenerator.Api.DTOs;

namespace LetterGenerator.Api.Services
{
    public interface IAuditService
    {
        Task RecordAsync(string userId, string activityType, string subject, string details);
        Task<IReadOnlyList<AuditLogDto>> GetRecentAsync(int count = 50);
    }
}
