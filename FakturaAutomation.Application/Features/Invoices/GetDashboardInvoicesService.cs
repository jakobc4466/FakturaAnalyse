using FakturaAutomation.Application.Contracts;

namespace FakturaAutomation.Application.Features.Invoices
{
    // Begge
    /// <summary>
    /// Represents GetDashboardInvoicesService.
    /// </summary>
    public sealed class GetDashboardInvoicesService
    {
        private readonly IInvoiceRepository _repo;
        private readonly IAuditService _audit;
        private readonly IInvoiceFileStorage _storage;
        private readonly InvoiceMatchAnalysisService _matchAnalysisService;
        private readonly IPdfRasterizer _pdf;
        private readonly IInvoiceExtractionService _extract;

        public GetDashboardInvoicesService(IInvoiceRepository repo, IAuditService auditService,
            IInvoiceFileStorage storage, InvoiceMatchAnalysisService matchAnalysisService,
            IPdfRasterizer pdf, IInvoiceExtractionService extract)
        {
            _repo = repo;
            _audit = auditService;
            _storage = storage;
            _matchAnalysisService = matchAnalysisService;
            _pdf = pdf;
            _extract = extract;
        }

        public async Task AddInvoiceFromEmailAsync(byte[] pdfBytes, CancellationToken ct = default)
        {
            var fileName = Guid.NewGuid().ToString() + ".pdf";
            await using var stream = new MemoryStream(pdfBytes);
            var storedFile = await _storage.SaveAsync(stream, fileName, ct);

            var existingId = await _repo.GetIdByFileHashAsync(storedFile.FileHash, ct);
            if (existingId.HasValue)
            {
                await _storage.DeleteAsync(storedFile.RelativePath, ct);
                await _audit.AddAsync(
                    action: "Invoice skipped",
                    details: $"File={fileName}; Reason=Duplicate hash; ExistingInvoiceId={existingId}",
                    correlationId: $"invoice:{existingId}",
                    ct: ct);
                return;
            }

            var pages = await _pdf.RasterizeToPngBase64Async(storedFile.FullPath, 3, ct);
            var extract = await _extract.ExtractAsync(pages, ct);
            var invoiceId = await _repo.CreateWithExtractAsync(storedFile.RelativePath, extract, storedFile.FileHash, ct);

            await _audit.AddAsync(
                action: "Invoice fetched from mail",
                details: $"InvoiceId={invoiceId}; File={fileName}; Source=System email fetch",
                correlationId: $"invoice:{invoiceId}",
                ct: ct);

            await _audit.AddAsync(
                action: "Fields extracted",
                details: $"InvoiceId={invoiceId}; BookingId={extract.BookingId}; Total={extract.Total} DKK; Nights={extract.Nights}; SourceHint={extract.SourceHint}",
                correlationId: $"invoice:{invoiceId}",
                ct: ct);

            await _matchAnalysisService.AnalyzeIfMatchedAsync(invoiceId, ct);

        }

        public async Task<IReadOnlyList<DashboardInvoiceDto>> GetAllAsync(
            string? statusFilter,
            CancellationToken ct)
        {
            var invoices = await _repo.GetAllAsync(ct);
            


            var rows = invoices
                .Select(i => new DashboardInvoiceDto
                {
                    Id = i.Id,
                    BookingId = i.BookingId.ToString() ?? "",
                    GroupingKey = InvoiceGroupingKey.BuildGroupingKey(i.BookingId, i.GuestNames,
                    i.CheckIn, i.CheckOut),
                    InvoiceNumber = i.InvoiceNumber,
                    Amount = i.Amount,    
                    FilePath = i.FilePath,
                    CreatedAt = i.InvoiceDate,
                    Status = i.Status,
                    CheckIn = i.CheckIn,
                    CheckOut = i.CheckOut,
                    ProfitsPerNight = i.ProfitPerNight,
                    Nights = i.Nights,
                    LastAnalyzedAt = i.LastAnalyzedAt,
                    AmountOfPeople = i.AmountOfGuest,
                    GuestNames = i.GuestNames
                })
                .ToList();

            if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "Alle")
                rows = rows.Where(r => r.Status == statusFilter).ToList();

            return rows.OrderByDescending(r => r.CreatedAt).ToList();

        }
    }
}
