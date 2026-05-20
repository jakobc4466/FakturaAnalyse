using FakturaAutomation.Application.Features.Invoices;
using FakturaAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

// Jakob
namespace FakturaAutomation.Web.Controllers
{
    /// <summary>
    /// Represents SettingsController.
    /// </summary>
    public class SettingsController : Controller
    {
        private readonly AnalysisSettingsService _settingsService;
        private readonly ReanalyzeAllInvoicesService _reanalyzeAllInvoicesService;

        public SettingsController(
            AnalysisSettingsService settingsService,
            ReanalyzeAllInvoicesService reanalyzeAllInvoicesService)
        {
            _settingsService = settingsService;
            _reanalyzeAllInvoicesService = reanalyzeAllInvoicesService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var settings = await _settingsService.GetSettingsAsync(ct);
            var model = MapToViewModel(settings);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(AnalysisSettingsViewModel model, CancellationToken ct)
        {
            var parsedValues = ParseAcceptedValues(model.AcceptedValues, out var invalidParts);

            if (invalidParts.Any())
            {
                ModelState.AddModelError(nameof(model.AcceptedValues), $"Ugyldige værdier: {string.Join(", ", invalidParts)}");
            }

            if (!parsedValues.Any())
            {
                ModelState.AddModelError(nameof(model.AcceptedValues), "Angiv mindst én accepteret værdi");
            }

            if (parsedValues.Count != model.AcceptedValueCount)
            {
                ModelState.AddModelError(nameof(model.AcceptedValueCount), "Antallet skal matche de angivne værdier");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var settings = new AnalysisSettingsDto
                {
                    AcceptedValueCount = model.AcceptedValueCount,
                    AcceptedValues = parsedValues,
                    RequireInterval = model.RequireInterval,
                    ToleranceAmount = model.ToleranceAmount,
                    TolerancePercentage = model.TolerancePercentage
                };

                await _settingsService.SaveSettingsAsync(settings, ct);
                var reanalyzedCount = await _reanalyzeAllInvoicesService.ReanalyzeAllAsync(ct);
                TempData["SuccesMessage"] = $"Indstillinger opdateret. Genanalyserede {reanalyzedCount} faktura(er).";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(model);
            }
        }

        private static AnalysisSettingsViewModel MapToViewModel(AnalysisSettingsDto settings)
        {
            return new AnalysisSettingsViewModel
            {
                AcceptedValueCount = settings.AcceptedValueCount,
                AcceptedValues = string.Join(", ", settings.AcceptedValues.Select(v => v.ToString("0.##", CultureInfo.InvariantCulture))),
                RequireInterval = settings.RequireInterval,
                ToleranceAmount = settings.ToleranceAmount,
                TolerancePercentage = settings.TolerancePercentage
            };
        }

        private static List<decimal> ParseAcceptedValues(string? values, out List<string> invalidParts)
        {
            invalidParts = new List<string>();
            if (string.IsNullOrWhiteSpace(values))
            {
                return new List<decimal>();
            }

            var separators = new[] { ',', ';', ' ' };
            var cultures = new[] { CultureInfo.GetCultureInfo("da-DK"), CultureInfo.InvariantCulture };

            var list = new List<decimal>();
            foreach (var part in values.Split(separators, StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = part.Trim();
                var parsedSuccessfully = false;
                foreach (var culture in cultures)
                {
                    if (decimal.TryParse(trimmed, NumberStyles.Number, culture, out var parsed))
                    {
                        list.Add(parsed);
                        parsedSuccessfully = true;
                        break;
                    }
                }

                if (!parsedSuccessfully)
                {
                    invalidParts.Add(trimmed);
                }
            }

            return list;
        }
    }
}
