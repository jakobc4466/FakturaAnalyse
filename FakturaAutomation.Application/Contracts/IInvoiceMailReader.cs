// Umut
namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Defines the contract for IInvoiceMailReader.
    /// </summary>
    public interface IInvoiceMailReader
    {
        Task<IReadOnlyList<byte[]>> FetchInvoicePdfsAsync(CancellationToken ct);
    }
}
