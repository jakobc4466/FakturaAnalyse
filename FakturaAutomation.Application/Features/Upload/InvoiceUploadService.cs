using FakturaAutomation.Application.Contracts;

// Umut
namespace FakturaAutomation.Application.Features.Upload
{
    /// <summary>
    /// Represents InvoiceUploadService.
    /// </summary>
    public sealed class InvoiceUploadService
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IInvoiceFileStorage _storage;
        private readonly UploadInvoiceHandler _handler;

        public InvoiceUploadService(
            IInvoiceRepository invoiceRepository,
            IInvoiceFileStorage storage,
            UploadInvoiceHandler handler)
        {
            _invoiceRepository = invoiceRepository;
            _storage = storage;
            _handler = handler;
        }

        public async Task<InvoiceUploadResult> UploadAsync(Stream content, string fileName, CancellationToken ct)
        {
            try
            {
                var storedFile = await _storage.SaveAsync(content, fileName, ct);

                var existingId = await _invoiceRepository.GetIdByFileHashAsync(storedFile.FileHash, ct);
                if (existingId.HasValue)
                {
                    await _storage.DeleteAsync(storedFile.RelativePath, ct);
                    return new InvoiceUploadResult(InvoiceUploadStatus.Duplicate);
                }

                await _handler.HandleAsync(storedFile, ct);
                return new InvoiceUploadResult(InvoiceUploadStatus.Uploaded);
            }
            catch (Exception ex)
            {
                return new InvoiceUploadResult(InvoiceUploadStatus.Failed, ex.Message);
            }
        }
    }
}
