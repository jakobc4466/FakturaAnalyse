// Jakob
namespace FakturaAutomation.Web.Models
{
    /// <summary>
    /// Represents InvoiceMatchRowViewModel.
    /// </summary>
    public class InvoiceMatchRowViewModel
    {
        public int InvoiceId { get; set; }
        public bool Selected { get; set; }
        public string BookingId { get; set; } = "";
        public string SupplierInvoiceId { get; set; } = "";
        public int? SupplierInvoiceDbId { get; set; }
        public decimal? SupplierAmount { get; set; }
        public string CustomerInvoiceId { get; set; } = "";
        public decimal CustomerAmount { get; set; }
        public decimal? Margin { get; set; }
        public string Status { get; set; } = "Uploadet";  // "OK" / "Manuel tjek" / "Uploadet"
        public decimal? Deviation { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? SupplierFileUrl { get; set; }
        public string? CustomerFileUrl { get; set; }
        public decimal? ProfitPerNight { get; set; }
        public int? AmountOfPeople { get; set; }
        public int Nights { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }

    }
}
