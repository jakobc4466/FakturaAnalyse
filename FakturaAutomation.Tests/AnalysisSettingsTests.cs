using FakturaAutomation.Domain.Entities.Invoices;
using Xunit;

namespace FakturaAutomation.Tests;

/// <summary>
/// Validates profit approval logic based on settings tolerance rules.
/// </summary>
public class AnalysisSettingsTests
{
    [Theory]
    [InlineData(40.9, true)]
    [InlineData(41.1, false)]
    [InlineData(79.2, true)]
    [InlineData(81.2, false)]
    public void IsApprovedProfit_UsesToleranceAroundDiscreteValues(decimal profit, bool expected)
    {
        var settings = new AnalysisSettings(
            acceptedValueCount: 2,
            acceptedValues: new[] { 40m, 80m },
            requireInterval: false,
            toleranceAmount: 1m,
            tolerancePercentage: null);

        Assert.Equal(expected, settings.IsApprovedProfit(profit));
    }

    [Fact]
    public void IsApprovedProfit_UsesIntervalWithTolerance()
    {
        var settings = new AnalysisSettings(
            acceptedValueCount: 2,
            acceptedValues: new[] { 40m, 80m },
            requireInterval: true,
            toleranceAmount: 2m,
            tolerancePercentage: null);

        Assert.True(settings.IsApprovedProfit(39m));
        Assert.False(settings.IsApprovedProfit(83m));
    }

    [Fact]
    public void IsApprovedProfit_PrefersLargestToleranceBetweenAmountAndPercentage()
    {
        var settings = new AnalysisSettings(
            acceptedValueCount: 1,
            acceptedValues: new[] { 40m },
            requireInterval: false,
            toleranceAmount: 1m,
            tolerancePercentage: 10m);

        Assert.True(settings.IsApprovedProfit(43.5m));
    }
}
