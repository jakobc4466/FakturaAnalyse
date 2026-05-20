// Umut
namespace FakturaAutomation.Web.Models
{
    /// <summary>
    /// Represents InvoiceRowViewModel.
    /// </summary>
    public class InvoiceRowViewModel
    {
        public bool Selected { get; set; }
        public string BookingId { get; set; } = "";
        public string InvoiceId { get; set; } = "";
        public decimal Amount { get; set; }

        public decimal LowerAmount { get; set; }
        public decimal HigherAmount { get; set; }
        public string Status { get; set; } = "Uploadet";  // "OK" / "Manuel tjek" / "Uploadet"
        public DateTime CreatedAt { get; set; }
        public string? FileUrl { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public decimal? ProfitPerNight { get; set; }


    }
}
