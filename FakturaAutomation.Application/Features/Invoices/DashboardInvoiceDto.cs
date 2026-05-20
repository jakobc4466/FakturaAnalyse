// Úmut
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents DashboardInvoiceDto.
    /// </summary>
    public sealed class DashboardInvoiceDto
    {
        public int Id { get; init; }
        public string BookingId { get; init; } = "";
        public string GroupingKey { get; init; } = string.Empty;
        public string InvoiceNumber { get; init; } = "";
        public decimal Amount { get; init; }
        public decimal LowerAmount { get; init; }
        public decimal HigherAmount { get; init; }
        public string? FilePath { get; init; }
        public DateTime CreatedAt { get; init; }

        public string Status { get; init; } = "Uploadet";

        public DateTime CheckIn { get; init; }
        public DateTime CheckOut { get; init; }
        public decimal? ProfitsPerNight { get; init; }
        public decimal? Difference { get; init; }
        public int? Nights { get; init; }
        public DateTime? LastAnalyzedAt { get; init; }
        public int? AmountOfPeople { get; set; }
        public IReadOnlyList<string> GuestNames { get; init; } = Array.Empty<string>();


    }
}
