using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.ValueObjects;


    // Jakob
    namespace FakturaAutomation.Application.Features.Invoices
    {
        /// <summary>
        /// Coordinates invoice matching and triggers profit analysis when a group is complete.
        /// </summary>
        public sealed class InvoiceMatchAnalysisService
        {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly AnalyzeInvoicesService _analyzeInvoicesService;

        public InvoiceMatchAnalysisService(
            IInvoiceRepository invoiceRepository,
            AnalyzeInvoicesService analyzeInvoicesService)
        {
            _invoiceRepository = invoiceRepository;
            _analyzeInvoicesService = analyzeInvoicesService;
        }

        public async Task AnalyzeIfMatchedAsync(int invoiceId, CancellationToken ct = default)
        {
            var invoice = await _invoiceRepository.GetByIdAsync(invoiceId, ct);
            if (invoice is null)
            {
                return;
            }

            var invoices = await _invoiceRepository.GetAllAsync(ct);

            var matched = invoices
                .Where(i => InvoiceGroupingKey.IsMatch(invoice, i))
                .ToList();

            if (matched.Count < 2)
            {
                return;
            }

            var analysisKey = InvoiceGroupingKey.BuildAnalysisKey(invoice);
            var bookings = matched.Select(i => new BookingAmount(
                BookingId: analysisKey,
                Amount: i.Amount,
                CheckIn: i.CheckIn,
                CheckOut: i.CheckOut,
                AmountOfPeople: i.AmountOfGuest ?? 1
            )).ToList();

            var allHaveRealBookingId = matched.All(i => i.BookingId.HasValue && i.BookingId.Value > 0);
            var singleBookingId = allHaveRealBookingId
                && matched.Select(i => i.BookingId!.Value).Distinct().Count() == 1;

            if (!singleBookingId)
            {
                // Fallback to a synthetic key when invoices cannot be tied to a single booking ID.
                var invoiceIds = matched.Select(i => i.Id).ToList();
                var fallbackKey = InvoiceGroupingKey.BuildFallbackKey(invoice.GuestNames, invoice.CheckIn, invoice.CheckOut);
                await _analyzeInvoicesService.AnalyzeAndPersistGroupAsync(
                    bookings,
                    invoiceIds,
                    fallbackKey,
                    ct);
                return;
            }

            await _analyzeInvoicesService.AnalyzeAndPersistAsync(bookings, ct);
        }
    }
}
