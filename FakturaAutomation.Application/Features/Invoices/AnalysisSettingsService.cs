using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.Entities.Invoices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


// Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Represents AnalysisSettingsService.
    /// </summary>
    public class AnalysisSettingsService
    {
        private readonly IAnalysisSettingsRepository _repository;

        public AnalysisSettingsService(IAnalysisSettingsRepository repository)
        {
            _repository = repository;
        }

        public async Task<AnalysisSettingsDto> GetSettingsAsync(CancellationToken ct = default)
        {
            var settings = await _repository.GetAsync(ct);
            return new AnalysisSettingsDto
            {
                AcceptedValueCount = settings.AcceptedValueCount,
                AcceptedValues = settings.AcceptedValues,
                RequireInterval = settings.RequireInterval,
                ToleranceAmount = settings.ToleranceAmount,
                TolerancePercentage = settings.TolerancePercentage
            };
        }

        public Task SaveSettingsAsync(AnalysisSettingsDto settings, CancellationToken ct = default)
        {
            var domainSettings = new AnalysisSettings(
                acceptedValueCount: settings.AcceptedValueCount,
                acceptedValues: settings.AcceptedValues,
                requireInterval: settings.RequireInterval,
                toleranceAmount: settings.ToleranceAmount,
                tolerancePercentage: settings.TolerancePercentage);

            return _repository.SaveAsync(domainSettings, ct);
        }

        public Task<AnalysisSettings> GetAsync(CancellationToken ct = default)
        {
            return _repository.GetAsync(ct);
        }

        public Task SaveAsync(AnalysisSettings settings, CancellationToken ct = default)
        {
            return _repository.SaveAsync(settings, ct);
        }
    }
}
