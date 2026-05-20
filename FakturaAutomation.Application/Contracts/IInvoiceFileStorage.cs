// Umut
namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Represents InvoiceFileLocation.
    /// </summary>
    public sealed record InvoiceFileLocation(string FullPath, string RelativePath, string FileName, string FileHash);

    public interface IInvoiceFileStorage
    {
        Task<InvoiceFileLocation> SaveAsync(Stream content, string fileName, CancellationToken ct);
        Task<InvoiceFileReadResult?> OpenReadAsync(string relativePath, CancellationToken ct);
        Task DeleteAsync(string relativePath, CancellationToken ct);
    }
}
