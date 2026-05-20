using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Umut
namespace FakturaAutomation.Domain.ValueObjects
{
    /// <summary>
    /// Represents PriceMatchResult.
    /// </summary>
    public sealed record PriceMatchResult(
        string BookingNumber,
        decimal LowerAmount,
        decimal HigherAmount,
        decimal Difference,
        decimal ProfitPerNight,
        int Nights,
        int AmountOfPeople,
        bool IsApproved
        );
}
