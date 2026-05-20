using FakturaAutomation.Application.Contracts;

// Umut
namespace FakturaAutomation.Application.Features.Upload
{
    /// <summary>
    /// Represents InvoiceFileService.
    /// </summary>
    public sealed class InvoiceFileService
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IInvoiceFileStorage _storage;

        public InvoiceFileService(IInvoiceRepository invoiceRepository, IInvoiceFileStorage storage)
        {
            _invoiceRepository = invoiceRepository;
            _storage = storage;
        }

        public async Task<InvoiceFileLookupResult> GetInvoiceFileAsync(int id, CancellationToken ct)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(id, ct);
            if (invoice == null || string.IsNullOrEmpty(invoice.FilePath))
            {
                return new InvoiceFileLookupResult(InvoiceFileLookupStatus.InvoiceNotFound, null);
            }

            var fileResult = await _storage.OpenReadAsync(invoice.FilePath, ct);
            if (fileResult == null)
            {
                return new InvoiceFileLookupResult(InvoiceFileLookupStatus.FileMissing, null);
            }

            return new InvoiceFileLookupResult(InvoiceFileLookupStatus.Found, fileResult);
        }
    }
}
