// Umut
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents InvoiceDetailsDto.
    /// </summary>
    public sealed class InvoiceDetailsDto
    {
        public int BookingId { get; init; }
        public DateTime CheckIn { get; init; }
        public DateTime CheckOut { get; init; }
        public int Nights { get; init; }
        public decimal LowerAmount { get; init; }
        public decimal HigherAmount { get; init; }
        public decimal Difference { get; init; }
        public int AmountOfPeople { get; init; }
        public decimal ProfitPerNight { get; init; }
        public string SourceHint { get; init; } = string.Empty;
        public IReadOnlyList<InvoiceSummaryDto> RelatedInvoices { get; init; } = Array.Empty<InvoiceSummaryDto>();
    }
}
