using FakturaAutomation.Domain.ValueObjects;

// Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents AnalyzeSelectedInvoicesService.
    /// </summary>
    public sealed class AnalyzeSelectedInvoicesService
    {
        private readonly AnalyzeInvoicesService _analyzeInvoicesService;

        public AnalyzeSelectedInvoicesService(AnalyzeInvoicesService analyzeInvoicesService)
        {
            _analyzeInvoicesService = analyzeInvoicesService;
        }

        public Task AnalyzeAsync(IReadOnlyCollection<AnalyzeInvoiceSelectionDto> selections, CancellationToken ct)
        {
            var bookings = selections
                .SelectMany(selection =>
                {
                    var results = new List<BookingAmount>();
                    var amountOfPeople = selection.AmountOfPeople > 0 ? selection.AmountOfPeople : 1;

                    if (selection.SupplierAmount.HasValue && selection.SupplierAmount.Value > 0)
                    {
                        results.Add(new BookingAmount(
                            BookingId: selection.BookingId,
                            Amount: selection.SupplierAmount.Value,
                            CheckIn: selection.CheckIn,
                            CheckOut: selection.CheckOut,
                            AmountOfPeople: amountOfPeople));
                    }

                    if (selection.CustomerAmount > 0)
                    {
                        results.Add(new BookingAmount(
                            BookingId: selection.BookingId,
                            Amount: selection.CustomerAmount,
                            CheckIn: selection.CheckIn,
                            CheckOut: selection.CheckOut,
                            AmountOfPeople: amountOfPeople));
                    }

                    return results;
                })
                .ToList();

            return _analyzeInvoicesService.AnalyzeAndPersistAsync(bookings, ct);
        }
    }
}
