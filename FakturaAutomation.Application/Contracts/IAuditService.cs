using FakturaAutomation.Domain.Entities.AuditTrail;

// Jakob

namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Defines the contract for IAuditService.
    /// </summary>
    public interface IAuditService
    {
        Task AddAsync(string action, string details, string? correlationId, CancellationToken ct);
        Task<IReadOnlyList<AuditEntry>> GetRecentAsync(int take, CancellationToken ct);

    }
}
