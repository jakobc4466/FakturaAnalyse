using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.Services;
using FakturaAutomation.Domain.ValueObjects;

// Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Runs profit-per-night analysis and persists the results with audit trails.
    /// </summary>
    public class AnalyzeInvoicesService
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly IAuditService _auditService;
        private readonly AnalysisSettingsService _analysisSettingsService;

        public AnalyzeInvoicesService(IInvoiceRepository invoiceRepository, IAuditService auditService, AnalysisSettingsService analysisSettingsService)
        {
            _invoiceRepository = invoiceRepository;
            _auditService = auditService;
            _analysisSettingsService = analysisSettingsService;
        }

        public async Task AnalyzeAndPersistAsync(
            List<BookingAmount> bookings,
            CancellationToken ct = default)
        {
            await AnalyzeAndPersistInternalAsync(
                bookings,
                (result, token) => _invoiceRepository.UpdateAnalysisForBookingAsync(
                    bookingId: int.Parse(result.BookingNumber),
                    profitPerNight: result.ProfitPerNight,
                    nights: result.Nights,
                    isApproved: result.IsApproved,
                    ct: token),
                result => $"booking:{result.BookingNumber}",
                "BookingId",
                ct);
        }

        public async Task AnalyzeAndPersistGroupAsync(
            List<BookingAmount> bookings,
            IReadOnlyCollection<int> invoiceIds,
            string correlationId,
            CancellationToken ct = default)
        {
            if (invoiceIds is null || invoiceIds.Count == 0)
            {
                return;
            }

            await AnalyzeAndPersistInternalAsync(
                bookings,
                (result, token) => _invoiceRepository.UpdateAnalysisForInvoicesAsync(
                    invoiceIds: invoiceIds,
                    profitPerNight: result.ProfitPerNight,
                    nights: result.Nights,
                    isApproved: result.IsApproved,
                    ct: token),
                _ => correlationId,
                "Match",
                ct);
        }

        private async Task AnalyzeAndPersistInternalAsync(
            List<BookingAmount> bookings,
            Func<PriceMatchResult, CancellationToken, Task> persistAsync,
            Func<PriceMatchResult, string> correlationIdFactory,
            string detailsKey,
            CancellationToken ct)
        {
            var settings = await _analysisSettingsService.GetAsync(ct);
            var results = BookingProfitDomainService.Analyze(bookings, settings);

            foreach (var result in results)
            {
                await persistAsync(result, ct);

                var decision = result.IsApproved ? "OK" : "Manuel tjek";
                // Record the automated decision for traceability in the audit log.
                await _auditService.AddAsync(
                    action: "System analysis",
                    details: $"{detailsKey}={result.BookingNumber}; Profit/Night={result.ProfitPerNight:N2} DKK; Nights={result.Nights}; Decision={decision}; Rule={settings.DescribeRule()}",
                    correlationId: correlationIdFactory(result),
                    ct: ct);
            }
        }
    }
}
