using FakturaAutomation.Application.Contracts;

// Umut
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents InvoiceDetailsService.
    /// </summary>
    public sealed class InvoiceDetailsService
    {
        private readonly IInvoiceRepository _repo;

        public InvoiceDetailsService(IInvoiceRepository repo)
        {
            _repo = repo;
        }

        public async Task<InvoiceDetailsDto?> GetByIdAsync(int id, CancellationToken ct)
        {
            var invoice = await _repo.GetByIdAsync(id, ct);
            if (invoice is null)
            {
                return null;
            }

            var groupingKey = InvoiceGroupingKey.BuildGroupingKey(
                invoice.BookingId,
                invoice.GuestNames,
                invoice.CheckIn,
                invoice.CheckOut);

            List<Domain.Entities.Invoices.Invoice> related;

            if (InvoiceGroupingKey.IsFallbackKey(groupingKey))
            {
                var allInvoices = await _repo.GetAllAsync(ct);
                related = allInvoices
                    .Where(i => InvoiceGroupingKey.BuildGroupingKey(i.BookingId, i.GuestNames, i.CheckIn, i.CheckOut) == groupingKey)
                    .ToList();
            }
            else
            {
                var bookingId = invoice.BookingId ?? 0;
                related = await _repo.GetByBookingIdAsync(bookingId, ct);
            }

            if (related.Count == 0)
            {
                related.Add(invoice);
            }

            var lowest = related.Min(x => x.Amount);
            var highest = related.Max(x => x.Amount);
            var difference = highest - lowest;
            var guests = related.Max(x => x.AmountOfGuest ?? 1);
            var checkIn = related.Min(i => i.CheckIn);
            var checkOut = related.Max(i => i.CheckOut);
            var nights = Math.Max(1, (int)(checkOut.Date - checkIn.Date).TotalDays);
            var profitPerNight = guests > 0 && nights > 0
                ? difference / guests / nights
                : 0;

            var relatedDtos = related
                .Select(i => new InvoiceSummaryDto
                {
                    Id = i.Id,
                    InvoiceNumber = i.InvoiceNumber,
                    Amount = i.Amount,
                    FilePath = i.FilePath
                })
                .ToList();

            return new InvoiceDetailsDto
            {
                BookingId = invoice.BookingId ?? 0,
                CheckIn = checkIn,
                CheckOut = checkOut,
                Nights = nights,
                LowerAmount = lowest,
                HigherAmount = highest,
                Difference = difference,
                ProfitPerNight = profitPerNight,
                AmountOfPeople = guests,
                SourceHint = invoice.SourceHint ?? string.Empty,
                RelatedInvoices = relatedDtos
            };
        }
    }
}
