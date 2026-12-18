using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Exercises
{
    /// <summary>Percentiles instead of averages: the average hides the requests people complain about.</summary>
    public static class LatencyStats
    {
        // EXERCISE 2a: The p-th percentile by the nearest-rank method.
        //   - No values, or p not in (0, 100]: ArgumentException.
        //   - Sort a copy (do not change the caller's list); rank = ceiling(p / 100 * count);
        //     the answer is the value at position rank - 1.
        //   Percentile(values, 50) is the median; Percentile(values, 100) is the maximum.
        public static double Percentile(IEnumerable<double> values, double p)
        {
            throw new NotImplementedException("TODO");
        }

        // EXERCISE 2b: Break requests down by a key (endpoint, line, server...) to find where the slow ones are.
        //   - One LatencyRow per key: the key, how many requests, their p50 and their p99.
        //   - Sorted by p99, slowest first; equal p99 by key.
        public static IReadOnlyList<LatencyRow> By(IEnumerable<RequestRecord> requests, Func<RequestRecord, string> key)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
