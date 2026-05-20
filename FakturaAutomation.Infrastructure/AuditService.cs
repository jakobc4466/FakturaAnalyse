using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.Entities.AuditTrail;
using FakturaAutomation.Infrastructure.Persistence;
using FakturaAutomation.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;

// Jakob
namespace FakturaAutomation.Infrastructure
{
    /// <summary>
    /// Represents AuditService.
    /// </summary>
    public sealed class AuditService : IAuditService
    {
        private readonly AppDbContext _db;

        public AuditService(AppDbContext db)
        {
            _db = db;
        }

        public async Task AddAsync(string action, string details, string? correlationId, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(action))
            {
                throw new ArgumentException("Action must be provided", nameof(action));
            }

            var entry = new AuditEntryEntity
            {
                Action = action,
                Details = details,
                CorrelationId = correlationId,
                OccurredAt = DateTime.UtcNow
            };

            _db.AuditEntries.Add(entry);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<IReadOnlyList<AuditEntry>> GetRecentAsync(int take, CancellationToken ct)
        {
            take = Math.Clamp(take, 1, 200);

            var entities = await _db.AuditEntries
                .AsNoTracking()
                .OrderByDescending(e => e.OccurredAt)
                .ThenByDescending(e => e.Id)
                .Take(take)
                .ToListAsync(ct);

            return entities
                .Select(e => new AuditEntry(e.Id, e.Action, e.Details, e.CorrelationId, e.OccurredAt))
                .ToList();
        }
    }
}
