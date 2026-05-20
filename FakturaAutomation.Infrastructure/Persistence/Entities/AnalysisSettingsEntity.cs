using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Umut
namespace FakturaAutomation.Infrastructure.Persistence.Entities
{
    /// <summary>
    /// Represents AnalysisSettingsEntity.
    /// </summary>
    public class AnalysisSettingsEntity
    {
        [Key]
        public int Id { get; set; }
        public int AcceptedValueCount { get; set; }
        public string AcceptedValuesCsv { get; set; } = string.Empty;
        public bool RequireInterval { get; set; }
        public decimal? ToleranceAmount { get; set; }
        public decimal? TolerancePercentage { get; set; }
    }
}
