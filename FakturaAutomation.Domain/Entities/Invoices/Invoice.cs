
// Jakob
namespace FakturaAutomation.Domain.Entities.Invoices
{
    /// <summary>
    /// Represents Invoice.
    /// </summary>
    public sealed class Invoice
    {
        public int Id { get; }
        public string InvoiceNumber { get; }
        public DateTime InvoiceDate { get; }
        public DateTime DueDate { get; }
        public int? BookingId { get; }
        public decimal Amount { get; }
        public string? FilePath { get; }
        public string? FileName { get; }
        public string? FileHash { get; }
        public DateTime CheckIn { get; }
        public DateTime CheckOut { get; }
        public decimal? ProfitPerNight { get; }
        public int? Nights { get; }
        public DateTime? LastAnalyzedAt { get; }
        public string Status { get; }
        public int? AmountOfGuest { get; }
        public IReadOnlyList<string> GuestNames { get; }
        public string SourceHint { get; }

        public Invoice(
            int id,
            string? invoiceNumber,
            DateTime invoiceDate,
            DateTime dueDate,
            int? bookingId,
            decimal amount,
            string? filePath,
            string? fileName,
            DateTime checkIn,
            DateTime checkOut,
            decimal? profitPerNight,
            int? nights,
            DateTime? lastAnalyzedAt,
            string status,
            int? amountOfPeople,
            IReadOnlyList<string>? guestNames = null,
            string? sourceHint = null,
            string? fileHash = null
            )
        {
            Id = id;
            InvoiceNumber = invoiceNumber ?? "";
            InvoiceDate = invoiceDate;
            DueDate = dueDate;
            BookingId = bookingId;
            Amount = amount;
            FilePath = filePath;
            FileName = fileName;
            FileHash = fileHash;
            CheckIn = checkIn;
            CheckOut = checkOut;
            ProfitPerNight = profitPerNight;
            Nights = nights;
            LastAnalyzedAt = lastAnalyzedAt;
            Status = status;
            AmountOfGuest = amountOfPeople;
            GuestNames = guestNames ?? Array.Empty<string>();
            SourceHint = sourceHint ?? "";

    }
}
}
