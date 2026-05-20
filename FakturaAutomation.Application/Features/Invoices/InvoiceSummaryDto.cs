// Umut
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents InvoiceSummaryDto.
    /// </summary>
    public sealed class InvoiceSummaryDto
    {
        public int Id { get; init; }
        public string InvoiceNumber { get; init; } = string.Empty;
        public decimal Amount { get; init; }
        public string? FilePath { get; init; }
    }
}
