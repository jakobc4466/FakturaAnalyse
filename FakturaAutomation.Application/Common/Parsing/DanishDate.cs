using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;


namespace FakturaAutomation.Application.Common.Parsing
{
    // Umut
    /// <summary>
    /// Provides parsing helpers for Danish date strings.
    /// </summary>
    public static class DanishDate
    {
        private static readonly string[] Formats = new[]
        { "dd-MM-yyyy","d-M-yyyy","dd/MM/yyyy","d/M/yyyy","dd.MM.yyyy","d.M.yyyy","yyyy-MM-dd" };

        private static readonly CultureInfo Da = new("da-DK");

        public static bool TryParse(string input, out DateTime date)
        {
            // Prefer strict formats first to avoid ambiguous day/month parsing.
            return DateTime.TryParseExact(input.Trim(), Formats, Da, DateTimeStyles.AssumeLocal, out date)
                || DateTime.TryParse(input, Da, DateTimeStyles.AssumeLocal, out date);
        }
    }
}
