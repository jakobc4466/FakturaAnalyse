using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.ValueObjects;

// Jakob
namespace FakturaAutomation.Application.Features.Invoices
{
    /// <summary>
    /// Rebuilds invoice groupings from scratch and re-runs invoice analysis
    /// across all stored invoices.
    ///
    /// This service is intended as a maintenance / recovery operation:
    /// - when grouping logic changes
    /// - when booking IDs are fixed later
    /// - when historical data must be re-evaluated
    /// </summary>
    public sealed class ReanalyzeAllInvoicesService
    {
        private readonly IInvoiceRepository _invoiceRepository;
        private readonly AnalyzeInvoicesService _analyzeInvoicesService;

        public ReanalyzeAllInvoicesService(
            IInvoiceRepository invoiceRepository,
            AnalyzeInvoicesService analyzeInvoicesService)
        {
            _invoiceRepository = invoiceRepository;
            _analyzeInvoicesService = analyzeInvoicesService;
        }

        /// <summary>
        /// Re-analyzes all invoices by:
        /// 1. Loading all invoices
        /// 2. Grouping invoices that belong together
        /// 3. Re-running invoice analysis per group
        ///
        /// Returns the number of invoices that were analyzed.
        /// </summary>
        public async Task<int> ReanalyzeAllAsync(CancellationToken ct = default)
        {
            // Load all invoices from persistence.
            var invoices = await _invoiceRepository.GetAllAsync(ct);

            // Nothing to do if there are no invoices.
            if (invoices.Count == 0)
            {
                return 0;
            }

            // Build logical groups of invoices that belong together.
            // Grouping is based on:
            // - shared booking ID
            // - OR shared fallback key (guest names + dates)
            // - including transitive connections
            var groups = BuildMatchGroups(invoices);

            var analyzedCount = 0;

            foreach (var group in groups)
            {
                // Single-invoice groups do not need comparison analysis.
                if (group.Count < 2)
                {
                    continue;
                }

                // Collect all real booking IDs present in this group.
                var bookingIds = group
                    .Where(i => HasRealBookingId(i.BookingId))
                    .Select(i => i.BookingId!.Value)
                    .Distinct()
                    .ToList();

                // Check whether:
                // - every invoice has a real booking ID
                // - and they all refer to the same booking
                var allHaveRealBookingId = group.All(i => HasRealBookingId(i.BookingId));
                var singleBookingId = allHaveRealBookingId && bookingIds.Count == 1;

                // Decide which analysis key to use:
                // - If the group is "clean" → use the real booking ID
                // - Otherwise → fall back to a deterministic guest+date key
                var analysisKey = singleBookingId
                    ? bookingIds[0].ToString()
                    : InvoiceGroupingKey.BuildFallbackKey(
                        group[0].GuestNames,
                        group[0].CheckIn,
                        group[0].CheckOut);

                // Convert invoices into BookingAmount inputs expected
                // by the analysis service.
                var bookings = group.Select(i => new BookingAmount(
                    BookingId: analysisKey,
                    Amount: i.Amount,
                    CheckIn: i.CheckIn,
                    CheckOut: i.CheckOut,
                    AmountOfPeople: i.AmountOfGuest ?? 1
                )).ToList();

                if (singleBookingId)
                {
                    // Simple case:
                    // All invoices belong to one real booking.
                    await _analyzeInvoicesService.AnalyzeAndPersistAsync(bookings, ct);
                }
                else
                {
                    // Ambiguous / mixed case:
                    // We explicitly pass invoice IDs so results
                    // are tied to this exact group only.
                    var invoiceIds = group.Select(i => i.Id).ToList();

                    await _analyzeInvoicesService.AnalyzeAndPersistGroupAsync(
                        bookings,
                        invoiceIds,
                        analysisKey,
                        ct);
                }

                analyzedCount += group.Count;
            }

            return analyzedCount;
        }

        /// <summary>
        /// Builds groups of invoices that should be analyzed together.
        ///
        /// Invoices are grouped if they share:
        /// - the same fallback key (guest names + check-in + check-out)
        /// - OR the same real booking ID
        ///
        /// Grouping is transitive:
        /// If A matches B and B matches C, then A, B, and C form one group.
        ///
        /// Union-Find (Disjoint Set Union) is used to efficiently build
        /// these connected components.
        /// </summary>
        private static List<List<Domain.Entities.Invoices.Invoice>> BuildMatchGroups(
            IReadOnlyList<Domain.Entities.Invoices.Invoice> invoices)
        {
            // Map invoice ID -> sequential index for union-find usage.
            var indexById = invoices
                .Select((invoice, index) => new { invoice.Id, index })
                .ToDictionary(x => x.Id, x => x.index);

            // Union-Find structure where each invoice starts in its own set.
            var unionFind = new UnionFind(invoices.Count);

            // Maps a grouping key to the first invoice index that used it.
            // Used to union all invoices sharing the same key.
            var keyMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var invoice in invoices)
            {
                var invoiceIndex = indexById[invoice.Id];

                // Always union by fallback key (guest + stay dates).
                var fallbackKey = InvoiceGroupingKey.BuildFallbackKey(
                    invoice.GuestNames,
                    invoice.CheckIn,
                    invoice.CheckOut);

                UnionForKey(fallbackKey, invoiceIndex, keyMap, unionFind);

                // Additionally union by booking ID if a real one exists.
                if (HasRealBookingId(invoice.BookingId))
                {
                    var bookingKey = $"booking:{invoice.BookingId!.Value}";
                    UnionForKey(bookingKey, invoiceIndex, keyMap, unionFind);
                }
            }

            // Build final groups by union-find root.
            return invoices
                .Select((invoice, index) => new
                {
                    invoice,
                    root = unionFind.Find(index)
                })
                .GroupBy(x => x.root)
                .Select(group => group.Select(x => x.invoice).ToList())
                .ToList();
        }

        /// <summary>
        /// Unions the current invoice with the first invoice
        /// that used the same key.
        ///
        /// If the key has not been seen before, it becomes the representative.
        /// </summary>
        private static void UnionForKey(
            string key,
            int invoiceIndex,
            Dictionary<string, int> keyMap,
            UnionFind unionFind)
        {
            if (keyMap.TryGetValue(key, out var existingIndex))
            {
                // Same key seen before → these invoices belong together.
                unionFind.Union(invoiceIndex, existingIndex);
                return;
            }

            // First occurrence of this key.
            keyMap[key] = invoiceIndex;
        }

        /// <summary>
        /// Determines whether a booking ID is considered valid.
        /// </summary>
        private static bool HasRealBookingId(int? bookingId)
        {
            return bookingId.HasValue && bookingId.Value > 0;
        }

        /// <summary>
        /// Union-Find (Disjoint Set Union) implementation.
        ///
        /// Used to efficiently compute connected components
        /// when relationships are discovered incrementally.
        /// </summary>
        private sealed class UnionFind
        {
            private readonly int[] _parent;
            private readonly int[] _rank;

            public UnionFind(int size)
            {
                _parent = new int[size];
                _rank = new int[size];

                // Initially, each element is its own parent (single-element set).
                for (var i = 0; i < size; i++)
                {
                    _parent[i] = i;
                    _rank[i] = 0;
                }
            }

            /// <summary>
            /// Finds the representative (root) of the set containing the item.
            /// Uses path compression to keep the structure shallow.
            /// </summary>
            public int Find(int item)
            {
                if (_parent[item] != item)
                {
                    _parent[item] = Find(_parent[item]);
                }

                return _parent[item];
            }

            /// <summary>
            /// Merges the sets containing the two items.
            /// Uses union by rank to minimize tree depth.
            /// </summary>
            public void Union(int left, int right)
            {
                var leftRoot = Find(left);
                var rightRoot = Find(right);

                if (leftRoot == rightRoot)
                {
                    return;
                }

                if (_rank[leftRoot] < _rank[rightRoot])
                {
                    _parent[leftRoot] = rightRoot;
                }
                else if (_rank[leftRoot] > _rank[rightRoot])
                {
                    _parent[rightRoot] = leftRoot;
                }
                else
                {
                    _parent[rightRoot] = leftRoot;
                    _rank[leftRoot]++;
                }
            }
        }
    }
}
