using System;
using System.Collections.Generic;
using System.Linq;
using FakturaAutomation.Domain.Entities.Invoices;
using FakturaAutomation.Domain.ValueObjects;

// Umut
namespace FakturaAutomation.Domain.Services
{
    /// <summary>
    /// Calculates profit-per-night comparisons for bookings based on invoice amounts.
    /// </summary>
    public static class BookingProfitDomainService
    {

        public static IReadOnlyCollection<PriceMatchResult> Analyze(
            IEnumerable<BookingAmount> invoices,
            AnalysisSettings settings)
        {
            if (invoices is null) throw new ArgumentNullException(nameof(invoices));
            if (settings is null) throw new ArgumentNullException(nameof(settings));

            return invoices
                .Where(i => !string.IsNullOrWhiteSpace(i.BookingId))
                // Compare only bookings with multiple invoices to establish a lower/higher amount.
                .GroupBy(i => i.BookingId)
                .Where(g => g.Count() >= 2)
                .Select(g =>
                {
                    var ordered = g.OrderBy(x => x.Amount).ToList();
                    var lower = ordered.First();  
                    var higher = ordered.Last();   

                    // Skip groups with no price delta, since there is no profit to analyze.
                    if (higher.Amount == lower.Amount)
                        return null;

                    var checkInDate = g.Min(x => x.CheckIn.Date);
                    var checkOutDate = g.Max(x => x.CheckOut.Date);

                    var nights = (int)(checkOutDate - checkInDate).TotalDays;
                    // Treat same-day check-in/out as a single night to avoid dividing by zero.
                    if (nights <= 0)
                        nights = 1;

                    var difference = higher.Amount - lower.Amount;
                    var amountOfPeople = g.Max(x => x.AmountOfPeople);
                    // Default to a single person when the invoice doesn't supply guest counts.
                    if (amountOfPeople <= 0)
                    {
                        amountOfPeople = 1;
                    }

                    // Normalize profit by guests and nights to match the policy thresholds.
                    var profitPerNight = difference / amountOfPeople / nights;

                    var isApproved = settings.IsApprovedProfit(profitPerNight);

                    return new PriceMatchResult(
                        BookingNumber: g.Key,
                        LowerAmount: lower.Amount,
                        HigherAmount: higher.Amount,
                        Difference: difference,
                        ProfitPerNight: profitPerNight,
                        Nights: nights,
                        IsApproved: isApproved,
                        AmountOfPeople: amountOfPeople
                    );
                })
                .Where(r => r is not null)!
                .ToArray()!;
        }
    }
}
