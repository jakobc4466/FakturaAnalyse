using FakturaAutomation.Application.Contracts;

// Umut
namespace FakturaAutomation.Application.Features.Upload
{
    /// <summary>
    /// Describes the outcome of an invoice file lookup.
    /// </summary>
    public enum InvoiceFileLookupStatus
    {
        Found,
        InvoiceNotFound,
        FileMissing
    }

    /// <summary>
    /// Represents the result of locating an invoice file and its metadata.
    /// </summary>
    public sealed record InvoiceFileLookupResult(InvoiceFileLookupStatus Status, InvoiceFileReadResult? File);
}
