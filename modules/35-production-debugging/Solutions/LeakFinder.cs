using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Solutions
{
    /// <summary>
    /// A leak is memory that only grows. One snapshot shows what is big; only a series shows what keeps
    /// growing, and that is what you are looking for.
    /// </summary>
    public static class LeakFinder
    {
        // EXERCISE 4: Find the types that grow in every snapshot.
        //   - Fewer than 2 snapshots, or all taken at the same moment: ArgumentException.
        //     Take them in time order (sort by TakenAt).
        //   - Every type seen in any snapshot is a candidate; a type missing from a snapshot has 0 bytes there.
        //   - A suspect grew strictly from each snapshot to the next, and by at least minGrowthBytes in total.
        //   - BytesPerHour = (last - first) / hours between first and last snapshot.
        //   - Sorted by BytesPerHour, fastest first.
        public static IReadOnlyList<LeakSuspect> Suspects(IEnumerable<HeapSnapshot> snapshots, long minGrowthBytes)
        {
            var series = snapshots.OrderBy(s => s.TakenAt).ToList();
            if (series.Count < 2) throw new ArgumentException("A trend needs at least two snapshots.");

            var hours = (series[series.Count - 1].TakenAt - series[0].TakenAt).TotalHours;
            if (hours <= 0) throw new ArgumentException("No time between the snapshots.");
            var types = series.SelectMany(s => s.BytesByType.Keys).Distinct();
            var suspects = new List<LeakSuspect>();

            foreach (var type in types)
            {
                var bytes = series.Select(s => BytesOf(s, type)).ToList();
                var steps = bytes.Zip(bytes.Skip(1), (before, after) => after > before);
                var alwaysGrows = steps.All(grew => grew);
                var growth = bytes[bytes.Count - 1] - bytes[0];
                if (!alwaysGrows || growth < minGrowthBytes) continue;

                suspects.Add(new LeakSuspect(type, bytes[0], bytes[bytes.Count - 1], growth / hours));
            }

            return suspects.OrderByDescending(s => s.BytesPerHour).ToList();
        }

        private static long BytesOf(HeapSnapshot snapshot, string type)
        {
            long bytes;
            return snapshot.BytesByType.TryGetValue(type, out bytes) ? bytes : 0;
        }
    }
}
