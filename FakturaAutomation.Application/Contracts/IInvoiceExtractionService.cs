using FakturaAutomation.Domain.Entities.Invoices;

// Jakob
namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Defines the contract for IInvoiceExtractionService.
    /// </summary>
    public interface IInvoiceExtractionService
    {
        Task<string> DebugInvoiceNumberAsync(
        IReadOnlyList<string> pngBase64Pages,
        CancellationToken ct);
        Task<InvoiceExtract> ExtractAsync(IReadOnlyList<string> pngBase64Pages, CancellationToken ct);
    }
}
