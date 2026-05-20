using System.Text.Json;
using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.Entities.Invoices;
using FakturaAutomation.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

// Begge
namespace FakturaAutomation.Infrastructure.Persistence
{
    /// <summary>
    /// Represents InvoiceRepository.
    /// </summary>
    public sealed class InvoiceRepository : IInvoiceRepository
    {
        private readonly AppDbContext _db;

        public InvoiceRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task AddAsync(Invoice invoice)
        {
            // Ensure every invoice has a booking identifier; fall back to a synthetic
            // negative ID so related invoices can still be grouped even when the
            // upstream system did not provide a booking reference.
            var bookingId = invoice.BookingId ?? await GenerateSyntheticBookingIdAsync(CancellationToken.None);

            // Map the domain aggregate to the persistence entity while preserving
            // all analysis metadata (status, profit, guests, etc.).
            var entity = new InvoiceEntity
            {
                InvoiceNumber = invoice.InvoiceNumber,
                InvoiceDate = invoice.InvoiceDate,
                DueDate = invoice.DueDate,
                BookingId = bookingId,
                Amount = invoice.Amount,
                FilePath = invoice.FilePath,
                FileName = invoice.FileName,
                FileHash = invoice.FileHash,
                CheckIn = invoice.CheckIn,
                CheckOut = invoice.CheckOut,
                ProfitPerNight = invoice.ProfitPerNight,
                Nights = invoice.Nights,
                LastAnalyzedAt = invoice.LastAnalyzedAt,
                Status = invoice.Status,
                AmountOfGuest = invoice.AmountOfGuest,
                GuestNamesJson = JsonSerializer.Serialize(invoice.GuestNames),
                SourceHint = invoice.SourceHint
            };

            // Stage the entity for insertion; SaveChangesAsync is called explicitly
            // by the caller to control transaction boundaries.
            await _db.Invoices.AddAsync(entity);
        }

        public async Task SaveChangesAsync()
        {
            await _db.SaveChangesAsync();
        }

        public async Task<IReadOnlyList<Invoice>> GetAllAsync(CancellationToken ct)
        {
            var entities = await _db.Invoices
                .AsNoTracking()
                .ToListAsync(ct);

            // Translate all persisted entities back into domain objects.
            return entities.Select(MapToDomain).ToList();
        }

        public async Task<Invoice?> GetByIdAsync(int id, CancellationToken ct)
        {
            var entity = await _db.Invoices
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.InvoiceId == id, ct);

            // Null indicates no matching entity was found.
            return entity is null ? null : MapToDomain(entity);
        }

        public async Task<Invoice?> GetByInvoiceNumberAsync(string invoiceNumber, CancellationToken ct)
        {
            var entity = await _db.Invoices
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.InvoiceNumber == invoiceNumber, ct);

            // Convert when found to keep domain logic insulated from EF entities.
            return entity is null ? null : MapToDomain(entity);
        }

        public async Task<int?> GetIdByFileHashAsync(string fileHash, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(fileHash))
            {
                return null;
            }

            var entity = await _db.Invoices
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.FileHash == fileHash, ct);

            // Return only the identifier so callers can short-circuit inserts.
            return entity?.InvoiceId;
        }

        public async Task<List<Invoice>> GetByBookingIdAsync(int bookingId, CancellationToken ct)
        {
            var entities = await _db.Invoices
                .AsNoTracking()
                .Where(i => i.BookingId == bookingId)
                .ToListAsync(ct);

            // Preserve ordering as returned from the database.
            return entities.Select(MapToDomain).ToList();
        }

        public async Task<int> CreateWithExtractAsync(
            string filePath,
            InvoiceExtract extract,
            string fileHash,
            CancellationToken ct)
        {
            // Avoid creating duplicates by reusing the existing invoice when a
            // matching file hash is already stored.
            var existingId = await GetIdByFileHashAsync(fileHash, ct);
            if (existingId.HasValue)
            {
                return existingId.Value;
            }

            var fileName = Path.GetFileName(filePath);

            // Use the extracted booking id when valid; otherwise generate a
            // synthetic booking id to keep grouping consistent.
            var parsedBookingId = int.TryParse(extract.BookingId, out var bookingId) && bookingId > 0
                ? bookingId
                : (int?)null;

            var resolvedBookingId = parsedBookingId ?? await GenerateSyntheticBookingIdAsync(ct);

            // Use conservative defaults for dates because we do not yet have
            // verified values from the extract.
            var entity = new InvoiceEntity
            {
                InvoiceNumber = extract.InvoiceNumber,
                InvoiceDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(14),
                BookingId = resolvedBookingId,
                Amount = extract.Total,
                FilePath = filePath,
                FileName = fileName,
                FileHash = fileHash,
                CheckIn = extract.CheckIn,
                CheckOut = extract.CheckOut,
                Status = "Uploadet",
                AmountOfGuest = extract.AmountOfPeople,
                GuestNamesJson = JsonSerializer.Serialize(extract.GuestNames),
                SourceHint = extract.SourceHint
            };

            // Insert immediately because the caller expects a new identity value.
            _db.Invoices.Add(entity);
            await _db.SaveChangesAsync(ct);

            return entity.InvoiceId;
        }

        public async Task UpdateAnalysisForBookingAsync(
            int bookingId,
            decimal profitPerNight,
            int nights,
            bool isApproved,
            CancellationToken ct = default)
        {
            var invoices = await _db.Invoices
                .Where(i => i.BookingId == bookingId)
                .ToListAsync(ct);

            // Translate the approval decision into the persisted status string.
            var status = isApproved ? "OK" : "Manuel tjek";
            var now = DateTime.UtcNow;

            foreach (var inv in invoices)
            {
                // Update analysis metadata for each invoice in the booking group.
                inv.Status = status;
                inv.ProfitPerNight = profitPerNight;
                inv.Nights = nights;
                inv.LastAnalyzedAt = now;
            }

            await _db.SaveChangesAsync(ct);
        }

        public async Task UpdateAnalysisForInvoicesAsync(
            IReadOnlyCollection<int> invoiceIds,
            decimal profitPerNight,
            int nights,
            bool isApproved,
            CancellationToken ct = default)
        {
            var invoices = await _db.Invoices
                .Where(i => invoiceIds.Contains(i.InvoiceId))
                .ToListAsync(ct);

            // Translate the approval decision into the persisted status string.
            var status = isApproved ? "OK" : "Manuel tjek";
            var now = DateTime.UtcNow;

            foreach (var inv in invoices)
            {
                // Apply analysis details to every matched invoice ID.
                inv.Status = status;
                inv.ProfitPerNight = profitPerNight;
                inv.Nights = nights;
                inv.LastAnalyzedAt = now;
            }

            await _db.SaveChangesAsync(ct);
        }

        public async Task DeleteByIdsAsync(IReadOnlyCollection<int> invoiceIds, CancellationToken ct)
        {
            var entities = await _db.Invoices
                .Where(i => invoiceIds.Contains(i.InvoiceId))
                .ToListAsync(ct);

            if (entities.Count == 0)
            {
                // Nothing to delete; exit early to avoid unnecessary save calls.
                return;
            }

            // Remove all matching entities in a single batch.
            _db.Invoices.RemoveRange(entities);
        }

        private async Task<int> GenerateSyntheticBookingIdAsync(CancellationToken ct)
        {
            var minExisting = await _db.Invoices
                .Where(i => i.BookingId < 0)
                .Select(i => (int?)i.BookingId)
                .MinAsync(ct);

            var minValue = minExisting ?? 0;

            // Negative IDs are reserved for synthetic bookings; decrement to
            // avoid collisions with earlier synthetic IDs.
            return minValue >= 0
                ? -1
                : minValue - 1;
        }

        private static Invoice MapToDomain(InvoiceEntity entity)
        {
            return new Invoice(
                id: entity.InvoiceId,
                invoiceNumber: entity.InvoiceNumber,
                invoiceDate: entity.InvoiceDate,
                dueDate: entity.DueDate,
                bookingId: entity.BookingId,
                amount: entity.Amount,
                filePath: entity.FilePath,
                fileName: entity.FileName,
                fileHash: entity.FileHash,
                checkIn: entity.CheckIn,
                checkOut: entity.CheckOut,
                profitPerNight: entity.ProfitPerNight,
                nights: entity.Nights,
                lastAnalyzedAt: entity.LastAnalyzedAt,
                status: entity.Status,
                amountOfPeople: entity.AmountOfGuest,
                guestNames: DeserializeGuestNames(entity.GuestNamesJson),
                sourceHint: entity.SourceHint
            );
        }

        private static IReadOnlyList<string> DeserializeGuestNames(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return Array.Empty<string>();
            }

            try
            {
                // Use a tolerant read to avoid failing invoice loads on bad data.
                return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
            catch (JsonException)
            {
                // If malformed JSON is stored, fall back to an empty list.
                return Array.Empty<string>();
            }
        }
    }
}
