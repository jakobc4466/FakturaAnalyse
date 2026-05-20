using FakturaAutomation.Domain.Entities.Invoices;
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
    /// Represents InvoiceEntity.
    /// </summary>
    public class InvoiceEntity
    {
        [Key]
        public int InvoiceId { get; set; }
        public string? InvoiceNumber { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }
        public int? BookingId { get; set; }
        public decimal Amount { get; set; }

        public string? FilePath { get; set; }
        public string? FileName { get; set; }
        public string? FileHash { get; set; }

        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public string Status { get; set; } = "Uploadet";
        public decimal? ProfitPerNight { get; set; }
        public int? Nights { get; set; }
        public int? AmountOfGuest { get; set; }
        public DateTime? LastAnalyzedAt { get; set; }
        public string GuestNamesJson { get; set; } = "[]";
        public string SourceHint { get; set; } = "";

    }
}
