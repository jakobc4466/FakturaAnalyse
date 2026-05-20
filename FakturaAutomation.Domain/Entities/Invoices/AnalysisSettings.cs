using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Jakob
namespace FakturaAutomation.Domain.Entities.Invoices
{
    /// <summary>
    /// Represents AnalysisSettings.
    /// </summary>
    public sealed class AnalysisSettings
    {
        public int AcceptedValueCount { get; }
        public IReadOnlyList<decimal> AcceptedValues { get; }
        public bool RequireInterval { get; }
        public decimal? ToleranceAmount { get; }
        public decimal? TolerancePercentage { get; }

        public AnalysisSettings(
            int acceptedValueCount,
            IEnumerable<decimal> acceptedValues,
            bool requireInterval,
            decimal? toleranceAmount,
            decimal? tolerancePercentage)
        {
            var values = acceptedValues?.ToList() ?? throw new ArgumentNullException(nameof(acceptedValues));
            if (!values.Any())
            {
                throw new ArgumentException("Accepted values cannot be empty", nameof(acceptedValues));
            }

            if (acceptedValueCount != values.Count)
            {
                throw new ArgumentException("Accepted value count must match provided accepted values", nameof(acceptedValueCount));
            }

            if (toleranceAmount.HasValue && toleranceAmount.Value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(toleranceAmount), "Tolerance amount cannot be negative");
            }

            if (tolerancePercentage.HasValue && tolerancePercentage.Value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tolerancePercentage), "Tolerance percentage cannot be negative");
            }

            AcceptedValueCount = acceptedValueCount;
            AcceptedValues = values;
            RequireInterval = requireInterval;
            ToleranceAmount = toleranceAmount;
            TolerancePercentage = tolerancePercentage;
        }

        public static AnalysisSettings CreateDefault()
        {
            var defaults = new[] { 40m, 80m };
            return new AnalysisSettings(defaults.Length, defaults, false, 1m, null);
        }

        public bool IsApprovedProfit(decimal profitPerNight)
        {
            if (RequireInterval)
            {
                var min = AcceptedValues.Min();
                var max = AcceptedValues.Max();
                return profitPerNight >= min - CalculateTolerance(min)
                    && profitPerNight <= max + CalculateTolerance(max);
            }

            return AcceptedValues.Any(value => IsWithinTolerance(profitPerNight, value));
        }

        public string DescribeRule()
        {
            var values = string.Join(", ", AcceptedValues.Select(v => v.ToString("N2", CultureInfo.InvariantCulture)));
            var toleranceParts = new List<string>();

            if (ToleranceAmount.HasValue)
            {
                toleranceParts.Add($"±{ToleranceAmount.Value:N2} DKK");
            }

            if (TolerancePercentage.HasValue)
            {
                toleranceParts.Add($"±{TolerancePercentage.Value:N2}%");
            }

            var tolerance = toleranceParts.Any()
                ? string.Join(" / ", toleranceParts)
                : "Ingen";

            var mode = RequireInterval ? "Interval" : "Præcise værdier";
            return $"{mode}: {values} (tolerance {tolerance})";
        }

        private bool IsWithinTolerance(decimal profit, decimal target)
        {
            var tolerance = CalculateTolerance(target);
            return Math.Abs(profit - target) <= tolerance;
        }

        private decimal CalculateTolerance(decimal reference)
        {
            var amount = ToleranceAmount ?? 0m;
            var percentage = TolerancePercentage.HasValue
                ? reference * (TolerancePercentage.Value / 100m)
                : 0m;

            return Math.Max(amount, percentage);
        }
    }
}
