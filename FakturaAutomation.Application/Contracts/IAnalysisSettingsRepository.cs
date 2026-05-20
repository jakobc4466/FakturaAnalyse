using FakturaAutomation.Domain.Entities.Invoices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Jakob
namespace FakturaAutomation.Application.Contracts
{
    /// <summary>
    /// Defines the contract for IAnalysisSettingsRepository.
    /// </summary>
    public interface IAnalysisSettingsRepository
    {
        Task<AnalysisSettings> GetAsync(CancellationToken ct = default);
        Task SaveAsync(AnalysisSettings settings, CancellationToken ct = default);
    }
}
