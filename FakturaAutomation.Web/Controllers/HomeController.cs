using FakturaAutomation.Application.Features.Upload;
using Microsoft.AspNetCore.Mvc;

// Begge
namespace FakturaAutomation.Web.Controllers
{
    /// <summary>
    /// Represents HomeController.
    /// </summary>
    public class HomeController : Controller
    {
        private readonly InvoiceFileService _invoiceFileService;
        private readonly InvoiceUploadService _invoiceUploadService;

        public HomeController(
            InvoiceFileService invoiceFileService,
            InvoiceUploadService invoiceUploadService)
        {
            _invoiceFileService = invoiceFileService;
            _invoiceUploadService = invoiceUploadService;
        }

        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoice(int id)
        {
            var result = await _invoiceFileService.GetInvoiceFileAsync(id, CancellationToken.None);
            if (result.Status == InvoiceFileLookupStatus.InvoiceNotFound)
            {
                return NotFound("Faktura ikke fundet i databasen.");
            }

            if (result.Status == InvoiceFileLookupStatus.FileMissing || result.File == null)
            {
                return NotFound("Selve filen mangler");
            }

            return File(result.File.Content, result.File.ContentType, result.File.FileName);

        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct = default)
        {
            const string ExpectedAction = "Upload";

            if (file == null || file.Length == 0)
            {
                TempData["ErrorMessage"] = "Ingen fil valgt. Vælg en fil.";
                return RedirectToAction(ExpectedAction);
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".pdf")
            {
                TempData["ErrorMessage"] = "Forkert filtype. Vælg en PDF-fil.";
                return RedirectToAction(ExpectedAction);
            }

            try
            {
                await using var stream = file.OpenReadStream();
                var result = await _invoiceUploadService.UploadAsync(stream, file.FileName, ct);
                if (result.Status == InvoiceUploadStatus.Duplicate)
                {
                    TempData["ErrorMessage"] = "Fakturaen findes allerede i systemet.";
                    return RedirectToAction(ExpectedAction);
                }

                if (result.Status == InvoiceUploadStatus.Failed)
                {
                    TempData["ErrorMessage"] = $"Der skete en fejl under upload: {result.ErrorMessage}";
                    return RedirectToAction(ExpectedAction);
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Der skete en fejl under upload: {ex.Message}";
            }

            return RedirectToAction(ExpectedAction);
        }
    }
}
