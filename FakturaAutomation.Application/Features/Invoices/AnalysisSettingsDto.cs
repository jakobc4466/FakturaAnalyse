// Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents AnalysisSettingsDto.
    /// </summary>
    public sealed class AnalysisSettingsDto
    {
        public int AcceptedValueCount { get; init; }
        public IReadOnlyList<decimal> AcceptedValues { get; init; } = Array.Empty<decimal>();
        public bool RequireInterval { get; init; }
        public decimal? ToleranceAmount { get; init; }
        public decimal? TolerancePercentage { get; init; }
    }
}
