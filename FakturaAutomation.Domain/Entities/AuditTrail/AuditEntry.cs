using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


// Umut
namespace FakturaAutomation.Domain.Entities.AuditTrail
{
    /// <summary>
    /// Represents AuditEntry.
    /// </summary>
    public sealed class AuditEntry
    {
        public AuditEntry(int id, string action, string details, string? correlationId, DateTime occurredAt)
        {
            Id = id;
            Action = action;
            Details = details;
            CorrelationId = correlationId;
            OccurredAt = occurredAt;
        }

        public int Id { get; }
        public string Action { get; }
        public string Details { get; }
        public string? CorrelationId { get; }
        public DateTime OccurredAt { get; }
    }
}
