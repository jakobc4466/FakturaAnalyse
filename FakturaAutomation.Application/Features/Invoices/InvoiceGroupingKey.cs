using FakturaAutomation.Domain.Entities.Invoices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Builds stable grouping keys to match invoices that belong together.
    /// </summary>
    public static class InvoiceGroupingKey
    {
        public static string BuildGroupingKey(
            int? bookingId,
            IReadOnlyList<string> guestNames,
            DateTime checkIn,
            DateTime checkOut)
        {
            if (HasRealBookingId(bookingId))
            {
                return $"booking:{bookingId}";
            }

            return BuildFallbackKeyInternal(guestNames, checkIn, checkOut);
        }

        public static string BuildAnalysisKey(Invoice invoice)
        {
            if (HasRealBookingId(invoice.BookingId))
            {
                return invoice.BookingId!.Value.ToString();
            }

            return BuildGroupingKey(invoice.BookingId, invoice.GuestNames, invoice.CheckIn, invoice.CheckOut);
        }

        public static bool IsMatch(Invoice left, Invoice right)
        {
            if (HasRealBookingId(left.BookingId) && HasRealBookingId(right.BookingId))
            {
                return left.BookingId == right.BookingId;
            }

            return BuildFallbackKeyInternal(left.GuestNames, left.CheckIn, left.CheckOut)
                == BuildFallbackKeyInternal(right.GuestNames, right.CheckIn, right.CheckOut);
        }

        public static string BuildFallbackKey(
            IReadOnlyList<string> guestNames,
            DateTime checkIn,
            DateTime checkOut)
        {
            return BuildFallbackKeyInternal(guestNames, checkIn, checkOut);
        }

        public static bool IsFallbackKey(string groupingKey)
        {
            return groupingKey.StartsWith("fallback:", StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasRealBookingId(int? bookingId)
        {
            return bookingId.HasValue && bookingId.Value > 0;
        }

        private static string BuildFallbackKeyInternal(
            IReadOnlyList<string> guestNames,
            DateTime checkIn,
            DateTime checkOut)
        {
            // Normalize guest names to ensure ordering/casing differences do not break matching.
            var normalizedNames = (guestNames ?? Array.Empty<string>())
                .Select(n => n?.Trim().ToLowerInvariant())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .OrderBy(n => n)
                .ToArray();

            var namesKey = normalizedNames.Any()
                ? string.Join('|', normalizedNames)
                : "nonames";

            var checkInKey = checkIn.Date == DateTime.MinValue
                ? "nodate"
                : checkIn.Date.ToString("yyyy-MM-dd");

            var checkOutKey = checkOut.Date == DateTime.MinValue
                ? "nodate"
                : checkOut.Date.ToString("yyyy-MM-dd");

            // The fallback key combines names and stay dates when a booking ID is missing.
            return $"fallback:{namesKey}:{checkInKey}:{checkOutKey}";
        }
    }
}
