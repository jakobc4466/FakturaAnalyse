using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Umut
namespace FakturaAutomation.Infrastructure.Persistence.Entities
{
    /// <summary>
    /// Represents AuditEntryEntity.
    /// </summary>
    public class AuditEntryEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(128)]
        public string Action { get; set; } = string.Empty;

        [Required]
        [MaxLength(2048)]
        public string Details { get; set; } = string.Empty;

        [MaxLength(64)]
        public string? CorrelationId { get; set; }

        public DateTime OccurredAt { get; set; }
    }
}
