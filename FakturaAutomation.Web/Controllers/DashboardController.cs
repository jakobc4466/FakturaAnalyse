
using FakturaAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using FakturaAutomation.Application.Features.Invoices;

// Begge
namespace FakturaAutomation.Web.Controllers
{
    /// <summary>
    /// Represents DashboardController.
    /// </summary>
    public class DashboardController : Controller
    {
        private readonly GetDashboardInvoicesService _dashboardService;
        private readonly AnalyzeSelectedInvoicesService _analyzeSelectedInvoicesService;
        private readonly DeleteInvoiceGroupService _deleteInvoiceGroupService;
        private readonly InvoiceDetailsService _invoiceDetailsService;
        private readonly InvoiceEmailImportService _invoiceEmailImportService;


        public DashboardController(
            GetDashboardInvoicesService dashboardService,
            AnalyzeSelectedInvoicesService analyzeSelectedInvoicesService,
            DeleteInvoiceGroupService deleteInvoiceGroupService,
            InvoiceDetailsService invoiceDetailsService,
            InvoiceEmailImportService invoiceEmailImportService)
        {
            _dashboardService = dashboardService;
            _analyzeSelectedInvoicesService = analyzeSelectedInvoicesService;
            _deleteInvoiceGroupService = deleteInvoiceGroupService;
            _invoiceDetailsService = invoiceDetailsService;
            _invoiceEmailImportService = invoiceEmailImportService;
        }
       
        [HttpGet]
        public async Task<IActionResult> Index(string? statusFilter = null, CancellationToken ct = default)
        {
            var dtos = await _dashboardService.GetAllAsync(statusFilter, ct);

            var rows = dtos
                .GroupBy(d => d.GroupingKey)
                .Select(group => MapGroupToRow(group.ToList()))
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            var total = rows.Count;
            var ok = rows.Count(r => r.Status == "OK");
            var manual = rows.Count(r => r.Status == "Manuel tjek");
            var autoRate = total > 0
                ? (int)Math.Round((double)ok * 100 / total)
                : 0;

            ViewBag.Total = total;
            ViewBag.Ok = ok;
            ViewBag.Manual = manual;
            ViewBag.AutoRate = autoRate;
            ViewBag.StatusFilter = statusFilter ?? "Alle";

            return View(rows);
        }

        private InvoiceMatchRowViewModel MapGroupToRow(List<DashboardInvoiceDto> invoices)
        {
            var ordered = invoices
                .OrderByDescending(i => i.Amount)
                .ToList();

            var customer = ordered.First();
            var supplier = ordered.Skip(1).FirstOrDefault();

            var checkIn = invoices.Min(i => i.CheckIn);
            var checkOut = invoices.Max(i => i.CheckOut);
            var nights = Math.Max(1, (int)(checkOut.Date - checkIn.Date).TotalDays);

            var margin = supplier is not null
                ? customer.Amount - supplier.Amount
                : (decimal?)null;

            var amountOfPeople = invoices.Max(i => i.AmountOfPeople);

            var profitPerNight = invoices
                .OrderByDescending(i => i.LastAnalyzedAt ?? DateTime.MinValue)
                .Select(i => i.ProfitsPerNight)
                .FirstOrDefault(p => p.HasValue);




            return new InvoiceMatchRowViewModel
            {
                InvoiceId = customer.Id,
                Selected = false,
                BookingId = customer.BookingId,
                SupplierInvoiceId = supplier?.InvoiceNumber ?? string.Empty,
                SupplierInvoiceDbId = supplier?.Id,
                SupplierAmount = supplier?.Amount,
                SupplierFileUrl = supplier?.FilePath,
                CustomerInvoiceId = customer.InvoiceNumber,
                CustomerAmount = customer.Amount,
                CustomerFileUrl = customer.FilePath,
                Margin = margin,
                Status = DetermineStatus(invoices),
                CreatedAt = invoices.Max(i => i.CreatedAt),
                ProfitPerNight = profitPerNight,
                Nights = nights,
                CheckIn = checkIn,
                CheckOut = checkOut,
                AmountOfPeople = amountOfPeople
            };
        }

        private static string DetermineStatus(IEnumerable<DashboardInvoiceDto> invoices)
        {
            if (invoices.Any(i => i.Status == "Manuel tjek"))
                return "Manuel tjek";

            if (invoices.Any(i => i.Status == "OK"))
                return "OK";

            return "Uploadet";
        }
        

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var details = await _invoiceDetailsService.GetByIdAsync(id, CancellationToken.None);

            if (details == null)
            {
                return NotFound();
            }

            var model = new InvoiceDetailsViewModel
            {
                BookingId = details.BookingId,
                CheckIn = details.CheckIn,
                CheckOut = details.CheckOut,
                Nights = details.Nights,
                LowerAmount = details.LowerAmount,
                HigherAmount = details.HigherAmount,
                Difference = details.Difference,
                ProfitPerNight = details.ProfitPerNight,
                AmountOfPeople = details.AmountOfPeople,
                SourceHint = details.SourceHint,
                RelatedInvoices = details.RelatedInvoices.ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var deletedCount = await _deleteInvoiceGroupService.DeleteByInvoiceIdAsync(id, ct);

            TempData["Toast"] = deletedCount > 0
                ? $"Slettet {deletedCount} faktura(er)."
                : "Kunne ikke finde fakturaen.";

            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        public async Task<IActionResult> FetchInvoicesFromEmail()
        {
            try
            {
                var count = await _invoiceEmailImportService.FetchAndStoreAsync(HttpContext.RequestAborted);
                TempData["SuccesMessage"] = $"Hentede {count} faktura-PDF'er";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Fejl under hentning af mails: {ex.Message}";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
