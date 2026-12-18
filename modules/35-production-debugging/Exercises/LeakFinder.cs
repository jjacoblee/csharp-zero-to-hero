using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Exercises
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
            throw new NotImplementedException("TODO");
        }

        private static long BytesOf(HeapSnapshot snapshot, string type)
        {
            long bytes;
            return snapshot.BytesByType.TryGetValue(type, out bytes) ? bytes : 0;
        }
    }
}
