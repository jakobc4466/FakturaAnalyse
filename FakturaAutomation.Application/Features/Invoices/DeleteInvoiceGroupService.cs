using FakturaAutomation.Application.Contracts;

// Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents DeleteInvoiceGroupService.
    /// </summary>
    public sealed class DeleteInvoiceGroupService
    {
        private readonly IInvoiceRepository _repo;
        private readonly IAuditService _auditService;

        public DeleteInvoiceGroupService(IInvoiceRepository repo, IAuditService auditService)
        {
            _repo = repo;
            _auditService = auditService;
        }

        public async Task<int> DeleteByInvoiceIdAsync(int invoiceId, CancellationToken ct)
        {
            var invoice = await _repo.GetByIdAsync(invoiceId, ct);
            if (invoice is null)
            {
                return 0;
            }

            var groupingKey = InvoiceGroupingKey.BuildGroupingKey(
                invoice.BookingId,
                invoice.GuestNames,
                invoice.CheckIn,
                invoice.CheckOut);

            var allInvoices = await _repo.GetAllAsync(ct);

            var invoiceIds = allInvoices
                .Where(i => InvoiceGroupingKey.BuildGroupingKey(i.BookingId, i.GuestNames, i.CheckIn, i.CheckOut) == groupingKey)
                .Select(i => i.Id)
                .ToList();

            if (invoiceIds.Count == 0)
            {
                return 0;
            }

            await _repo.DeleteByIdsAsync(invoiceIds, ct);
            await _repo.SaveChangesAsync();

            await _auditService.AddAsync(
                action: "Invoice group deleted",
                details: $"InvoiceIds={string.Join(",", invoiceIds)}; GroupingKey={groupingKey}",
                correlationId: $"invoice-group:{groupingKey}",
                ct: ct);

            return invoiceIds.Count;
        }
    }
}
