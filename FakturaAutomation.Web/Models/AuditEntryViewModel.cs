// Umut
namespace FakturaAutomation.Web.Models
{
    /// <summary>
    /// Represents AuditEntryViewModel.
    /// </summary>
    public sealed class AuditEntryViewModel
    {
        public int Id { get; init; }
        public string Action { get; init; } = string.Empty;
        public string Details { get; init; } = string.Empty;
        public string? CorrelationId { get; init; }

        public DateTime OccurredAt { get; init; }
    }
}
