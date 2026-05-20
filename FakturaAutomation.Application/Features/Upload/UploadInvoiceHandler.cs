using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Application.Features.Invoices;
using FakturaAutomation.Domain.Entities.Invoices;

// Umut
namespace FakturaAutomation.Application.Features.Upload
{
    /// <summary>
    /// Represents UploadInvoiceHandler.
    /// </summary>
    public sealed class UploadInvoiceHandler
    {
        private readonly IPdfRasterizer _pdf;
        private readonly IInvoiceExtractionService _extract;
        private readonly IInvoiceRepository _repo;
        private readonly IAuditService _audit;
        private readonly InvoiceMatchAnalysisService _matchAnalysisService;

        public UploadInvoiceHandler(IPdfRasterizer pdf, IInvoiceExtractionService extract,
            IInvoiceRepository repo, IAuditService audit, InvoiceMatchAnalysisService matchAnalysisService)
        { _pdf = pdf; _extract = extract; _repo = repo; _audit = audit; _matchAnalysisService = matchAnalysisService; }

        public async Task<int> HandleAsync(InvoiceFileLocation storedFile, CancellationToken ct)
        {
            var pages = await _pdf.RasterizeToPngBase64Async(storedFile.FullPath, 3, ct);
            var extract = await _extract.ExtractAsync(pages, ct); 

            var id = await _repo.CreateWithExtractAsync(storedFile.RelativePath, extract, storedFile.FileHash, ct);

            var correlationId = $"invoice:{id}";

            await _audit.AddAsync(
                action: "Invoice uploaded",
                details: $"InvoiceId={id}; File={storedFile.FileName}; Source=User upload",
                correlationId: correlationId,
                ct: ct);

            await _audit.AddAsync(
                action: "Fields extracted",
                details: $"InvoiceId={id}; BookingId={extract.BookingId}; Total={extract.Total} DKK; Nights={extract.Nights}; SourceHint={extract.SourceHint}",
                correlationId: correlationId,
                ct: ct);

            await _matchAnalysisService.AnalyzeIfMatchedAsync(id, ct);

            return id;
        }
    }
}
