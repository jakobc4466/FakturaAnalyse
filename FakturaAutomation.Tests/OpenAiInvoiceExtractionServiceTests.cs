using System.Net;
using System.Text;
using System.Text.Json;
using FakturaAutomation.Domain.Entities.Invoices;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FakturaAutomation.Tests;

/// <summary>
/// Tests structured extraction mapping for OpenAI invoice parsing.
/// </summary>
public class OpenAiInvoiceExtractionServiceTests
{
    [Fact]
    public async Task ExtractAsync_MapsStructuredResponseToInvoiceExtract()
    {
        var dtoJson = JsonSerializer.Serialize(new
        {
            invoiceNumber = "INV-2024-001",
            stayPeriodStart = "01.02.2024",
            stayPeriodEnd = "03.02.2024",
            bookingNumber = "BK-777",
            priceExVatDKK = 800.0m,
            price = 1000.0m,
            numberOfPeople = 2,
            guestNames = new[] { "Ada", "Bob" },
            source_hint = "Nettobeløb"
        });

        var responseJson = JsonSerializer.Serialize(new
        {
            choices = new[]
            {
                new { message = new { content = dtoJson } }
            }
        });

        var handler = new StubHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
        });

        var config = new ConfigurationManager
        {
            ["OpenAI:ApiKey"] = "test"
        };

        var service = new OpenAiInvoiceExtractionService(new HttpClient(handler), config);

        var result = await service.ExtractAsync(new[] { "base64data" }, CancellationToken.None);

        Assert.Equal("BK-777", result.BookingId);
        Assert.Equal("INV-2024-001", result.InvoiceNumber);
        Assert.Equal(800.0m, result.Total);
        Assert.Equal(1000.0m, result.TotalPrice);
        Assert.Equal(800.0m, result.PriceExVAT);
        Assert.Equal(2, result.AmountOfPeople);
        Assert.Equal(new DateTime(2024, 2, 1), result.CheckIn);
        Assert.Equal(new DateTime(2024, 2, 3), result.CheckOut);
        Assert.Equal(new[] { "Ada", "Bob" }, result.GuestNames);
    }

    /// <summary>
    /// Stubs HTTP responses for OpenAI API calls.
    /// </summary>
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpResponseMessage _response;

        public StubHttpMessageHandler(HttpResponseMessage response)
        {
            _response = response;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_response);
        }
    }
}
