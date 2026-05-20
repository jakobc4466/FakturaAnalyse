using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.Entities.Invoices;
using FakturaAutomation.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

// Jakob
namespace FakturaAutomation.Infrastructure.Persistence
{
    /// <summary>
    /// Represents AnalysisSettingsRepository.
    /// </summary>
    public sealed class AnalysisSettingsRepository : IAnalysisSettingsRepository
    {
        private readonly AppDbContext _dbContext;

        public AnalysisSettingsRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<AnalysisSettings> GetAsync(CancellationToken ct = default)
        {
            var entity = await _dbContext.AnalysisSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(ct);

            return entity is null
                ? AnalysisSettings.CreateDefault()
                : MapToDomain(entity);
        }

        public async Task SaveAsync(AnalysisSettings settings, CancellationToken ct = default)
        {
            var entity = await _dbContext.AnalysisSettings.FirstOrDefaultAsync(ct);

            if (entity is null)
            {
                entity = new AnalysisSettingsEntity();
                _dbContext.AnalysisSettings.Add(entity);
            }

            entity.AcceptedValueCount = settings.AcceptedValueCount;
            entity.AcceptedValuesCsv = string.Join(';', settings.AcceptedValues.Select(v => v.ToString(CultureInfo.InvariantCulture)));
            entity.RequireInterval = settings.RequireInterval;
            entity.ToleranceAmount = settings.ToleranceAmount;
            entity.TolerancePercentage = settings.TolerancePercentage;

            await _dbContext.SaveChangesAsync(ct);
        }

        private static AnalysisSettings MapToDomain(AnalysisSettingsEntity entity)
        {
            var values = ParseCsv(entity.AcceptedValuesCsv);
            if (!values.Any())
            {
                return AnalysisSettings.CreateDefault();
            }
            var count = entity.AcceptedValueCount == values.Count
                ? entity.AcceptedValueCount
                : values.Count;
            return new AnalysisSettings(
                acceptedValueCount: count,
                acceptedValues: values,
                requireInterval: entity.RequireInterval,
                toleranceAmount: entity.ToleranceAmount,
                tolerancePercentage: entity.TolerancePercentage);
        }

        private static IReadOnlyList<decimal> ParseCsv(string? csv)
        {
            if (string.IsNullOrWhiteSpace(csv))
            {
                return new List<decimal>();
            }

            var separators = new[] { ';', ',', ' ' };
            var values = csv
                .Split(separators, StringSplitOptions.RemoveEmptyEntries)
                .Select(v =>
                {
                    if (decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedInvariant))
                    {
                        return parsedInvariant;
                    }

                    if (decimal.TryParse(v, NumberStyles.Number, CultureInfo.GetCultureInfo("da-DK"), out var parsedLocal))
                    {
                        return parsedLocal;
                    }

                    return (decimal?)null;
                })
                .Where(v => v.HasValue)
                .Select(v => v!.Value)
                .ToList();

            return values;
        }
    }
}
