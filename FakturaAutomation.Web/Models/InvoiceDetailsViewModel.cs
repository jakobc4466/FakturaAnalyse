using FakturaAutomation.Application.Features.Invoices;

// Umut
namespace FakturaAutomation.Web.Models
{
    /// <summary>
    /// Represents InvoiceDetailsViewModel.
    /// </summary>
    public class InvoiceDetailsViewModel
    {
        public int BookingId { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int Nights { get; set; }
        public decimal LowerAmount { get; set; }
        public decimal HigherAmount { get; set; }
        public decimal Difference { get; set; }
        public int AmountOfPeople { get; set; }
        public decimal ProfitPerNight { get; set; }

        public List<InvoiceSummaryDto> RelatedInvoices { get; set; } = new();
        public string SourceHint { get; set; } = "";
    }
}
