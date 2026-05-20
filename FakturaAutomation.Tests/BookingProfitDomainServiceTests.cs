using FakturaAutomation.Domain.Entities.Invoices;
using FakturaAutomation.Domain.Services;
using FakturaAutomation.Domain.ValueObjects;
using Xunit;

namespace FakturaAutomation.Tests;

/// <summary>
/// Covers profit-per-night calculations for booking invoices.
/// </summary>
public class BookingProfitDomainServiceTests
{
    [Fact]
    public void Analyze_ComputesProfitPerNightAcrossDatesAndPeople()
    {
        var settings = AnalysisSettings.CreateDefault();
        var bookingId = "B-123";
        var invoices = new[]
        {
            new BookingAmount(bookingId, 1000m, new DateTime(2024, 1, 1), new DateTime(2024, 1, 3), 2),
            new BookingAmount(bookingId, 1600m, new DateTime(2024, 1, 2), new DateTime(2024, 1, 4), 2)
        };

        var result = BookingProfitDomainService.Analyze(invoices, settings).Single();

        Assert.Equal(1000m, result.LowerAmount);
        Assert.Equal(1600m, result.HigherAmount);
        Assert.Equal(600m, result.Difference);
        Assert.Equal(3, result.Nights);
        Assert.Equal(100m, result.ProfitPerNight);
    }

    [Fact]
    public void Analyze_DefaultsToOneNightAndOnePersonWhenMissing()
    {
        var settings = AnalysisSettings.CreateDefault();
        var bookingId = "B-999";
        var invoices = new[]
        {
            new BookingAmount(bookingId, 500m, new DateTime(2024, 2, 2), new DateTime(2024, 2, 2), 0),
            new BookingAmount(bookingId, 700m, new DateTime(2024, 2, 2), new DateTime(2024, 2, 2), 0)
        };

        var result = BookingProfitDomainService.Analyze(invoices, settings).Single();

        Assert.Equal(1, result.Nights);
        Assert.Equal(1, result.AmountOfPeople);
        Assert.Equal(200m, result.ProfitPerNight);
    }
}
