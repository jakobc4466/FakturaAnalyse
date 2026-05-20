using FakturaAutomation.Domain.Entities.Invoices;

// Begge
namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Defines the contract for IInvoiceRepository.
    /// </summary>
    public interface IInvoiceRepository
    {
        Task<int> CreateWithExtractAsync(
            string filePath,
            InvoiceExtract extract,
            string fileHash,
            CancellationToken ct);

        Task AddAsync(Invoice invoice);
        Task SaveChangesAsync();
        Task<IReadOnlyList<Invoice>> GetAllAsync(CancellationToken ct);
        Task<Invoice?> GetByIdAsync(int id, CancellationToken ct);
        Task<Invoice?> GetByInvoiceNumberAsync(string invoiceNumber, CancellationToken ct);
        Task<int?> GetIdByFileHashAsync(string fileHash, CancellationToken ct);

        Task<List<Invoice>> GetByBookingIdAsync(int bookingId, CancellationToken token);
        Task UpdateAnalysisForBookingAsync(
            int bookingId,
            decimal profitPerNight,
            int nights,
            bool isApproved,
            CancellationToken ct = default);

        Task UpdateAnalysisForInvoicesAsync(
            IReadOnlyCollection<int> invoiceIds,
            decimal profitPerNight,
            int nights,
            bool isApproved,
            CancellationToken ct = default);

        Task DeleteByIdsAsync(IReadOnlyCollection<int> invoiceIds, CancellationToken ct);
    }
}
