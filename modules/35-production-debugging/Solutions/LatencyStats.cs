using System;
using System.Collections.Generic;
using System.Linq;
using M35.ProductionDebugging.Support;

namespace M35.ProductionDebugging.Solutions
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
            var sorted = values.OrderBy(v => v).ToList();
            if (sorted.Count == 0) throw new ArgumentException("No values.");
            if (p <= 0 || p > 100) throw new ArgumentException("p must be above 0 and at most 100.");

            var rank = (int)Math.Ceiling(p / 100 * sorted.Count);
            return sorted[rank - 1];
        }

        // EXERCISE 2b: Break requests down by a key (endpoint, line, server...) to find where the slow ones are.
        //   - One LatencyRow per key: the key, how many requests, their p50 and their p99.
        //   - Sorted by p99, slowest first; equal p99 by key.
        public static IReadOnlyList<LatencyRow> By(IEnumerable<RequestRecord> requests, Func<RequestRecord, string> key)
        {
            return requests
                .GroupBy(key)
                .Select(g =>
                {
                    var ms = g.Select(r => r.Milliseconds).ToList();
                    return new LatencyRow(g.Key, ms.Count, Percentile(ms, 50), Percentile(ms, 99));
                })
                .OrderByDescending(row => row.P99)
                .ThenBy(row => row.Key, StringComparer.Ordinal)
                .ToList();
        }
    }
}
