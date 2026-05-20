using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Jakob
namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Defines the contract for IPdfRasterizer.
    /// </summary>
    public interface IPdfRasterizer
    {
        Task<IReadOnlyList<string>> RasterizeToPngBase64Async(string pdfPath, int maxPages, CancellationToken ct);
    }
}
