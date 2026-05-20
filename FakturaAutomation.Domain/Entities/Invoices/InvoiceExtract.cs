using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FakturaAutomation.Domain.ValueObjects;

// Jakob
namespace FakturaAutomation.Domain.Entities.Invoices
{
    /// <summary>
    /// Represents InvoiceExtract.
    /// </summary>
    public sealed class InvoiceExtract
    {
        public string BookingId { get; init; } = "";
        public string? InvoiceNumber { get; init; }
        public Decimal Total { get; init; } = 0m;
        public int AmountOfPeople { get; init; }
        public IReadOnlyList<string> GuestNames { get; init; } = Array.Empty<string>();
        public decimal PriceExVAT { get; init; }
        public decimal TotalPrice { get; init; }
        public string SourceHint { get; init; } = "";
        public DateTime CheckIn { get; init; }
        public DateTime CheckOut { get; init; }
        public int Nights => (CheckOut - CheckIn).Days;
    }
}
