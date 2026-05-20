// Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents AnalyzeInvoiceSelectionDto.
    /// </summary>
    public sealed class AnalyzeInvoiceSelectionDto
    {
        public string BookingId { get; init; } = string.Empty;
        public decimal? SupplierAmount { get; init; }
        public decimal CustomerAmount { get; init; }
        public DateTime CheckIn { get; init; }
        public DateTime CheckOut { get; init; }
        public int AmountOfPeople { get; init; }
    }
}
