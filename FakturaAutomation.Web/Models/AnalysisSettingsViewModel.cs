using System.ComponentModel.DataAnnotations;

// jakob
namespace FakturaAutomation.Web.Models
{
    /// <summary>
    /// Represents AnalysisSettingsViewModel.
    /// </summary>
    public class AnalysisSettingsViewModel
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Angiv hvor mange værdier der er accepteret")]
        [Display(Name = "Antal accepterede værdier")]
        public int AcceptedValueCount { get; set; }

        [Required]
        [Display(Name = "Accepterede værdier (kommasepareret)")]
        public string AcceptedValues { get; set; } = string.Empty;

        [Display(Name = "Kræv interval")]
        public bool RequireInterval { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Tolerance i kroner kan ikke være negativ")]
        [Display(Name = "Tolerance i kroner")]
        public decimal? ToleranceAmount { get; set; }

        [Range(0, 100, ErrorMessage = "Tolerance i procent skal være mellem 0 og 100")]
        [Display(Name = "Tolerance i procent")]
        public decimal? TolerancePercentage { get; set; }
    }
}
