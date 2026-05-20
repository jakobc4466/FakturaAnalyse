using FakturaAutomation.Application.Contracts;

// Umut
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Imports invoice PDFs from email and forwards them to dashboard ingestion.
    /// </summary>
    public sealed class InvoiceEmailImportService
    {
        private readonly IInvoiceMailReader _reader;
        private readonly GetDashboardInvoicesService _dashboardInvoicesService;

        public InvoiceEmailImportService(
            IInvoiceMailReader reader,
            GetDashboardInvoicesService dashboardInvoicesService)
        {
            _reader = reader;
            _dashboardInvoicesService = dashboardInvoicesService;
        }

        public async Task<int> FetchAndStoreAsync(CancellationToken ct)
        {
            var pdfs = await _reader.FetchInvoicePdfsAsync(ct);

            foreach (var pdf in pdfs)
            {
                // Each PDF is treated as a separate invoice upload for processing.
                await _dashboardInvoicesService.AddInvoiceFromEmailAsync(pdf, ct);
            }

            return pdfs.Count;
        }
    }
}
