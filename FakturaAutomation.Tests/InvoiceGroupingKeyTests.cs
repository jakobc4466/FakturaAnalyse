using FakturaAutomation.Application.Features.Invoices;
using FakturaAutomation.Domain.Entities.Invoices;
using Xunit;

namespace FakturaAutomation.Tests;

/// <summary>
/// Verifies grouping key behavior for matching invoices.
/// </summary>
public class InvoiceGroupingKeyTests
{
    [Fact]
    public void BuildGroupingKey_WithBookingId_UsesBookingPrefix()
    {
        var key = InvoiceGroupingKey.BuildGroupingKey(123, new[] { "Alice" }, DateTime.Today, DateTime.Today);

        Assert.Equal("booking:123", key);
    }

    [Fact]
    public void BuildGroupingKey_UsesFallbackWithNormalizedNamesAndDates()
    {
        var key = InvoiceGroupingKey.BuildGroupingKey(
            null,
            new[] { "  Bob ", "Alice" },
            new DateTime(2024, 5, 1),
            new DateTime(2024, 5, 3));

        Assert.Equal("fallback:alice|bob:2024-05-01:2024-05-03", key);
    }

    [Fact]
    public void BuildGroupingKey_UsesFallbackWhenNoNamesOrDates()
    {
        var key = InvoiceGroupingKey.BuildGroupingKey(null, Array.Empty<string>(), DateTime.MinValue, DateTime.MinValue);

        Assert.Equal("fallback:nonames:nodate:nodate", key);
        Assert.True(InvoiceGroupingKey.IsFallbackKey(key));
    }

    [Fact]
    public void BuildAnalysisKey_UsesBookingIdWhenPresent()
    {
        var invoice = new Invoice(
            id: 1,
            invoiceNumber: "INV-1",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow,
            bookingId: 456,
            amount: 100m,
            filePath: null,
            fileName: null,
            checkIn: DateTime.Today,
            checkOut: DateTime.Today,
            profitPerNight: null,
            nights: null,
            lastAnalyzedAt: null,
            status: "Uploadet",
            amountOfPeople: 1,
            guestNames: new[] { "Alice" });

        Assert.Equal("456", InvoiceGroupingKey.BuildAnalysisKey(invoice));
    }

    [Fact]
    public void IsMatch_UsesBookingIdWhenBothPresent()
    {
        var left = new Invoice(
            id: 1,
            invoiceNumber: "INV-1",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow,
            bookingId: 123,
            amount: 100m,
            filePath: null,
            fileName: null,
            checkIn: new DateTime(2024, 4, 1),
            checkOut: new DateTime(2024, 4, 3),
            profitPerNight: null,
            nights: null,
            lastAnalyzedAt: null,
            status: "Uploadet",
            amountOfPeople: 1,
            guestNames: new[] { "Alice" });

        var right = new Invoice(
            id: 2,
            invoiceNumber: "INV-2",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow,
            bookingId: 123,
            amount: 200m,
            filePath: null,
            fileName: null,
            checkIn: new DateTime(2024, 4, 10),
            checkOut: new DateTime(2024, 4, 12),
            profitPerNight: null,
            nights: null,
            lastAnalyzedAt: null,
            status: "Uploadet",
            amountOfPeople: 1,
            guestNames: new[] { "Different" });

        Assert.True(InvoiceGroupingKey.IsMatch(left, right));
    }

    [Fact]
    public void IsMatch_FallsBackToNamesAndDatesWhenBookingMissing()
    {
        var left = new Invoice(
            id: 1,
            invoiceNumber: "INV-1",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow,
            bookingId: 123,
            amount: 100m,
            filePath: null,
            fileName: null,
            checkIn: new DateTime(2024, 4, 1),
            checkOut: new DateTime(2024, 4, 3),
            profitPerNight: null,
            nights: null,
            lastAnalyzedAt: null,
            status: "Uploadet",
            amountOfPeople: 1,
            guestNames: new[] { "Alice", "Bob" });

        var right = new Invoice(
            id: 2,
            invoiceNumber: "INV-2",
            invoiceDate: DateTime.UtcNow,
            dueDate: DateTime.UtcNow,
            bookingId: null,
            amount: 200m,
            filePath: null,
            fileName: null,
            checkIn: new DateTime(2024, 4, 1),
            checkOut: new DateTime(2024, 4, 3),
            profitPerNight: null,
            nights: null,
            lastAnalyzedAt: null,
            status: "Uploadet",
            amountOfPeople: 1,
            guestNames: new[] { " Bob ", "Alice" });

        Assert.True(InvoiceGroupingKey.IsMatch(left, right));
    }
}
