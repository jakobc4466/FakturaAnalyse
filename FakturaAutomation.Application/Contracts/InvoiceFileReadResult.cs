using System.IO;

namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Represents InvoiceFileReadResult.
    /// </summary>
    public sealed record InvoiceFileReadResult(Stream Content, string FileName, string ContentType);
}
