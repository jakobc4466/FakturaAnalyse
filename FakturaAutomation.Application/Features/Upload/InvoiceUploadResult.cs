// Umut
namespace FakturaAutomation.Application.Features.Upload
{
    /// <summary>
    /// Describes the outcome of an invoice upload attempt.
    /// </summary>
    public enum InvoiceUploadStatus
    {
        Uploaded,
        Duplicate,
        Failed
    }

    /// <summary>
    /// Represents the result of uploading an invoice.
    /// </summary>
    public sealed record InvoiceUploadResult(InvoiceUploadStatus Status, string? ErrorMessage = null);
}
