using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;

// Jakob
namespace FakturaAutomation.Web.Controllers
{
    /// <summary>
    /// Represents AuditController.
    /// </summary>
    public class AuditController : Controller
    {
        private readonly IAuditService _auditService;

        public AuditController(IAuditService auditService)
        {
            _auditService = auditService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var entries = await _auditService.GetRecentAsync(50, ct);

            var viewModel = entries
                .Select(e => new AuditEntryViewModel
                {
                    Id = e.Id,
                    Action = e.Action,
                    Details = e.Details,
                    CorrelationId = e.CorrelationId,
                    OccurredAt = e.OccurredAt.ToLocalTime()
                })
                .ToList();

            return View(viewModel);
        }
    }
}
