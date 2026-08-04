using System;

namespace LetterGenerator.Core.Entities
{
    public class AuditLog
    {
        public int Id { get; set; }
        public string UserId { get; set; } = null!;
        public string ActivityType { get; set; } = null!;
        public string Subject { get; set; } = null!;
        public string Details { get; set; } = null!;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
