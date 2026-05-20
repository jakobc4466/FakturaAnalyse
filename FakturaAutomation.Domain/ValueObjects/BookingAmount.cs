using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


// Umut
namespace FakturaAutomation.Domain.ValueObjects
{
    /// <summary>
    /// Represents BookingAmount.
    /// </summary>
    public sealed record BookingAmount(
        string BookingId,
        decimal Amount,
        DateTime CheckIn,
        DateTime CheckOut,
        int AmountOfPeople = 1
    );
}
